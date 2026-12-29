using Elsa.Workflows;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Entities;
using Elsa.Workflows.Management.Filters;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Services;

public sealed class WorkflowTaskSync(WorkflowsDbContext db, IWorkflowInstanceStore instances,
    IMultiTenantContextAccessor<AppTenantInfo> tenant, IEventBus bus, ILogger<WorkflowTaskSync> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        await SyncDocumentsAsync(ct).ConfigureAwait(false);
        Guid cursor = Guid.Empty;
        while (true)
        {
            var batch = await db.WorkflowTaskAssignments.Include(a => a.WorkflowTask)
                .Where(t => t.Status == "Pending" && t.ClosedAtUtc == null && t.Id.CompareTo(cursor) > 0)
                .OrderBy(t => t.Id).Take(100).ToListAsync(ct).ConfigureAwait(false);
            if (batch.Count == 0)
            {
                break;
            }
            cursor = batch[^1].Id;
            var filter = new WorkflowInstanceFilter { Ids = batch.Select(t => t.InstanceId).Distinct().ToArray() };
            var states = (await instances.FindManyAsync(filter, ct).ConfigureAwait(false)).ToDictionary(x => x.Id);
            var actionable = new List<WorkflowTaskAssignment>();
            foreach (var task in batch)
            {
                // The initial Elsa transaction may still be committing. Missing state alone
                // is not evidence of cancellation.
                if (!states.TryGetValue(task.InstanceId, out var instance))
                {
                    continue;
                }
                if (Reconcile(task, instance))
                {
                    actionable.Add(task);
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

            foreach (WorkflowTaskAssignment task in actionable)
            {
                await PublishAssignmentAsync(task, ct).ConfigureAwait(false);
            }
            db.ChangeTracker.Clear();
        }
    }

    internal static bool IsWaiting(WorkflowInstance instance, Guid assignmentId) =>
        instance.WorkflowState.Bookmarks.Any(bookmark =>
            bookmark.Metadata?.TryGetValue("taskId", out var id) == true && id == assignmentId.ToString());

    // Only a committed wait on the current instance can trigger a notification.
    private bool Reconcile(WorkflowTaskAssignment task, WorkflowInstance instance)
    {
        var state = instance.WorkflowState;
        bool cancelled = instance.SubStatus == WorkflowSubStatus.Cancelled;
        bool ended = instance.Status == WorkflowStatus.Finished || instance.SubStatus == WorkflowSubStatus.Faulted;
        bool waiting = IsWaiting(instance, task.Id);
        bool accepted = state.Properties.ContainsKey($"task-response:{task.Id}");
        if (task.AttemptId is { } attempt)
        {
            if (!accepted && !ended && task.ClaimedAtUtc > DateTime.UtcNow.AddMinutes(-5))
            {
                return false;
            }
            if (accepted)
            {
                task.Complete();
                db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "Completed", attempt));
                return false;
            }
            // A timeout alone is inconclusive. Only a committed suspension at the
            // original wait without a receipt permits a reviewer to try again.
            if (!ended && waiting && instance.SubStatus != WorkflowSubStatus.Suspended) return false;
            task.Release();
            db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "ClaimReleased", attempt));
        }

        // A fast competing branch can retire a wait before the first poll.
        bool wasBound = task.ReadyAtUtc.HasValue || state.Properties.ContainsKey($"task-wait:{task.Id}");
        if (cancelled)
        {
            task.Cancel("Workflow cancelled by request");
            db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "Cancelled"));
        }
        else if (ended || (!waiting && wasBound))
        {
            task.RetireWait();
            db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "WaitEnded"));
        }
        else if (waiting && task.WorkflowTask.InstanceId == task.InstanceId &&
            task.WorkflowTask.ExecutionStatus == "Running")
        {
            if (task.ReadyAtUtc is null) task.Ready();
            return task.NotifiedAtUtc is null;
        }
        return false;
    }

    private async Task PublishAssignmentAsync(WorkflowTaskAssignment task, CancellationToken ct)
    {
        try
        {
            await bus.PublishAsync(new UserActionWorkflowWaited(task.Id, task.ReadyAtUtc!.Value,
                tenant.MultiTenantContext.TenantInfo?.Id, task.WorkflowTask.CorrelationId, "Workflows",
                task.InstanceId, task.AssigneeUserId, task.TitleOverride ?? task.WorkflowTask.Title,
                task.Message, task.SourceUrl, task.WorkflowTask.ReferenceId, task.ReferenceId), ct).ConfigureAwait(false);
            task.Notified();
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            db.Entry(task).State = EntityState.Detached;
            logger.LogWarning(ex, "Retrying workflow notification for task {TaskId} on next pass", task.Id);
        }
    }

    private async Task SyncDocumentsAsync(CancellationToken ct)
    {
        Guid cursor = Guid.Empty;
        while (true)
        {
            var documents = await db.WorkflowTasks.Where(d => d.FinishedAtUtc == null && d.Id.CompareTo(cursor) > 0)
                .OrderBy(d => d.Id).Take(100).ToListAsync(ct).ConfigureAwait(false);
            if (documents.Count == 0) return;
            cursor = documents[^1].Id;
            var filter = new WorkflowInstanceFilter { Ids = documents.Select(d => d.InstanceId).Distinct().ToArray() };
            var states = (await instances.FindManyAsync(filter, ct).ConfigureAwait(false)).ToDictionary(i => i.Id);
            foreach (var document in documents)
            {
                if (!states.TryGetValue(document.InstanceId, out var instance)) continue;
                if (instance.SubStatus == WorkflowSubStatus.Cancelled)
                    db.UserActionLogs.Add(document.Cancel("Workflow cancelled by request"));
                else if (instance.SubStatus == WorkflowSubStatus.Faulted)
                    document.Observe("Failed");
                else
                    document.Observe(instance.Status == WorkflowStatus.Finished ? "Completed" : "Running");
            }

            try
            {
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException)
            {
                // A concurrent update won. The next pass reads the committed state.
            }
            db.ChangeTracker.Clear();
        }
    }
}
