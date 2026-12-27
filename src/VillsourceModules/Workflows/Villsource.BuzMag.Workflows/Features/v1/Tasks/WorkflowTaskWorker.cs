using Elsa.Common.Multitenancy;
using Elsa.Workflows;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Data;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks;

// A pending row is also the durable delivery request. Observe committed Elsa state,
// never the transient removal of a bookmark during execution of a competing branch.
public sealed class WorkflowTaskWorker(IServiceScopeFactory scopes, ILogger<WorkflowTaskWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>();
                var tenants = await store.GetAllAsync().ConfigureAwait(false);
                foreach (var tenant in tenants.Where(t => t.IsActive))
                {
                    try
                    {
                        await SyncTenantAsync(tenant, stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogError(ex, "Workflow task sync failed for tenant {TenantId}", tenant.Id);
                    }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Unable to enumerate workflow tenants");
            }
        }
    }

    private async Task SyncTenantAsync(AppTenantInfo tenant, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        await using var elsa = services.GetRequiredService<ITenantScopeFactory>().CreateScope(
            new Tenant { Id = tenant.Id, Name = tenant.Name ?? tenant.Id });
        await elsa.ServiceProvider.GetRequiredService<WorkflowTaskSync>().RunAsync(ct).ConfigureAwait(false);
    }
}

public sealed class WorkflowTaskSync(WorkflowsDbContext db, IWorkflowInstanceStore instances,
    IMultiTenantContextAccessor<AppTenantInfo> tenant, IEventBus bus, ILogger<WorkflowTaskSync> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        Guid cursor = Guid.Empty;
        while (true)
        {
            var batch = await db.Assignments.Where(t => t.Status == "Pending" && t.ClosedAtUtc == null && t.Id.CompareTo(cursor) > 0)
                .OrderBy(t => t.Id).Take(100).ToListAsync(ct).ConfigureAwait(false);
            if (batch.Count == 0) break;
            cursor = batch[^1].Id;
            var filter = new WorkflowInstanceFilter { Ids = batch.Select(t => t.InstanceId).Distinct().ToArray() };
            var states = (await instances.FindManyAsync(filter, ct).ConfigureAwait(false)).ToDictionary(x => x.Id);
            foreach (var task in batch)
            {
                // The initial Elsa transaction may still be committing. Missing state alone
                // is not evidence of cancellation.
                if (!states.TryGetValue(task.InstanceId, out var instance)) continue;
                var state = instance.WorkflowState;
                bool ended = instance.Status == WorkflowStatus.Finished;
                bool waiting = state.Bookmarks.Any(b => b.Metadata?.TryGetValue("taskId", out var id) == true &&
                    id == task.Id.ToString());
                bool accepted = state.Properties.ContainsKey($"task-response:{task.Id}");
                if (task.AttemptId is { } attempt)
                {
                    if (task.ClaimedAtUtc > DateTime.UtcNow.AddMinutes(-5)) continue;
                    if (accepted)
                    {
                        task.Complete();
                        db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "Completed", attempt));
                        continue;
                    }
                    task.Release();
                }

                // A fast competing branch can retire a wait before the first poll.
                bool wasBound = task.ReadyAtUtc.HasValue || state.Properties.ContainsKey($"task-wait:{task.Id}");
                if (ended || (!waiting && wasBound))
                {
                    task.RetireWait();
                    db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "WaitEnded"));
                }
                else if (waiting && task.ReadyAtUtc is null)
                {
                    task.Ready();
                }
            }

            try
            {
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException)
            {
                // A response won the race. Re-read this batch on the next pass.
                db.ChangeTracker.Clear();
                continue;
            }

            foreach (var task in batch.Where(t => t.Status == "Pending" && t.ReadyAtUtc.HasValue &&
                         t.NotifiedAtUtc is null && t.AttemptId is null))
            {
                try
                {
                    await bus.PublishAsync(new UserActionWorkflowWaited(task.Id, task.ReadyAtUtc!.Value,
                        tenant.MultiTenantContext.TenantInfo?.Id, task.CorrelationId, "Workflows",
                        task.InstanceId, task.AssigneeUserId, task.Title, task.Message, task.SourceUrl, task.DocumentTaskId), ct).ConfigureAwait(false);
                    task.Notified();
                    await db.SaveChangesAsync(ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    db.Entry(task).State = EntityState.Detached;
                    logger.LogWarning(ex, "Retrying workflow notification for task {TaskId} on next pass", task.Id);
                }
            }
            db.ChangeTracker.Clear();
        }
    }
}
