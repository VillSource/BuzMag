using Elsa.Workflows.Helpers;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Filters;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Data;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

public sealed record TaskActionTarget(Guid TaskId, string BookmarkId);

public interface ITaskActions
{
    Task<HashSet<Guid>> VisibleAsync(string instanceId, CancellationToken ct = default);
    Task<TaskActionTarget[]> ResolveAsync(string instanceId, string eventName, CancellationToken ct = default);
    Task RecordAsync(TriggerUserActionCommand command, Guid? taskId, Guid attempt, string eventName, string kind,
        string? reason, CancellationToken ct = default);
    Task<bool> ResumeAsync(TriggerUserActionCommand command, TaskActionTarget target, Guid attempt,
        string action, Dictionary<string, object> input, CancellationToken ct = default);
}

public sealed class TaskActions(WorkflowsDbContext db, ICurrentUser user, IServiceScopeFactory scopes,
    IBookmarkStore store, IWorkflowResumer resumer, IWorkflowInstanceStore instances, IHttpContextAccessor http) : ITaskActions
{
    private IQueryable<WorkflowTask> Assigned(string instanceId)
    {
        Guid actor = user.GetUserId();
        if (actor == Guid.Empty) throw new UnauthorizedException("Missing user identity.");
        return db.Assignments.Where(t => t.InstanceId == instanceId && t.AssigneeUserId == actor &&
            t.Status == "Pending" && t.ReadyAtUtc != null && t.AttemptId == null);
    }

    public Task<HashSet<Guid>> VisibleAsync(string instanceId, CancellationToken ct = default) =>
        Assigned(instanceId).Select(t => t.Id).ToHashSetAsync(ct);

    public async Task<TaskActionTarget[]> ResolveAsync(string instanceId, string eventName, CancellationToken ct = default)
    {
        var visible = await VisibleAsync(instanceId, ct).ConfigureAwait(false);
        if (visible.Count == 0) return [];

        var waits = await store.FindManyAsync(new BookmarkFilter
        {
            WorkflowInstanceId = instanceId, Name = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>()
        }, ct).ConfigureAwait(false);

        // Two matches are enough to detect an ambiguous action for the same assignee.
        var matches = new List<TaskActionTarget>(2);
        foreach (var wait in waits)
        {
            if (wait.Metadata?.TryGetValue("taskId", out var key) == true &&
                Guid.TryParse(key, out var id) && visible.Contains(id) &&
                wait.Metadata.TryGetValue("eventName", out var name) && name == eventName)
            {
                matches.Add(new TaskActionTarget(id, wait.Id));
                if (matches.Count == 2) break;
            }
        }
        return matches.ToArray();
    }

    public async Task RecordAsync(TriggerUserActionCommand command, Guid? taskId, Guid attempt, string eventName,
        string kind, string? reason, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        // A failed task write must not be retried by saving its audit entry.
        await using var scope = scopes.CreateAsyncScope();
        var audit = scope.ServiceProvider.GetRequiredService<WorkflowsDbContext>();
        audit.UserActionLogs.Add(new UserActionLog
        {
            ActorId = user.GetUserId(), TaskId = taskId, InstanceId = command.InstanceId,
            Action = command.Action, Kind = kind, AttemptId = attempt, EventName = eventName,
            Reason = reason, CorrelationId = System.Diagnostics.Activity.Current?.TraceId.ToString()
        });
        await audit.SaveChangesAsync(ct).ConfigureAwait(false);
        if (http.HttpContext is { } context) context.Items[UserActionAuditMiddleware.Handled] = true;
    }

    public async Task<bool> ResumeAsync(TriggerUserActionCommand command, TaskActionTarget target, Guid attempt,
        string action, Dictionary<string, object> input, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(target);
        var task = await Assigned(command.InstanceId).SingleOrDefaultAsync(t => t.Id == target.TaskId, ct).ConfigureAwait(false);
        if (task is null) return false;

        task.Claim(attempt, action);
        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(task).State = EntityState.Detached;
            return false;
        }

        // An exception may follow a committed Elsa resume. Leave the claim for reconciliation.
        var result = await resumer.ResumeAsync(target.BookmarkId, input, ct).ConfigureAwait(false);
        var instance = await instances.FindAsync(new WorkflowInstanceFilter { Id = task.InstanceId }, ct).ConfigureAwait(false);
        if (result is not null && instance is null)
            throw new InvalidOperationException("Cannot confirm workflow state after resuming task.");

        bool accepted = instance?.WorkflowState.Properties.ContainsKey($"task-response:{task.Id}") == true;
        if (accepted)
        {
            task.Complete();
            db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "Completed", attempt));
        }
        else
        {
            task.Release();
        }
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return accepted;
    }
}
