using Elsa.Workflows.Helpers;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Filters;
using FSH.Framework.Core.Context;
using FSH.Modules.Identity.Contracts.Services;
using FSH.Framework.Core.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Specifications;
using Villsource.BuzMag.Workflows.Features.v1.UserActions;
using Villsource.BuzMag.Workflows.Middleware;

namespace Villsource.BuzMag.Workflows.Services;

public sealed class TaskActions(WorkflowsDbContext db, ICurrentUser user, IServiceScopeFactory scopes,
    IBookmarkStore store, IWorkflowResumer resumer, IWorkflowInstanceStore instances, IHttpContextAccessor http, IUserPermissionService permissions) : ITaskActions
{
    public async Task<TaskActionTarget[]> VisibleAsync(string instanceId, CancellationToken ct = default)
    {
        Guid actor = user.GetUserId();
        if (actor == Guid.Empty) throw new UnauthorizedException("Missing user identity.");

        var document = await db.WorkflowTasks.AsNoTracking().SingleOrDefaultAsync(
            d => d.InstanceId == instanceId && d.ExecutionStatus == "Running", ct).ConfigureAwait(false);
        if (document is null) return [];

        var reviews = await db.WorkflowTaskAssignments.AsNoTracking().AwaitingAction()
            .Where(t => t.WorkflowTaskId == document.Id && t.InstanceId == instanceId)
            .ToDictionaryAsync(t => t.Id, ct).ConfigureAwait(false);
        var waits = await store.FindManyAsync(new BookmarkFilter
        {
            WorkflowInstanceId = instanceId, Name = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>()
        }, ct).ConfigureAwait(false);

        var targets = new List<TaskActionTarget>();
        foreach (var wait in waits.OrderBy(w => w.CreatedAt).ThenBy(w => w.Id, StringComparer.Ordinal))
        {
            WorkflowTaskAssignment? review = null;
            if (wait.Metadata?.TryGetValue("taskId", out var key) == true &&
                (!Guid.TryParse(key, out Guid id) || !reviews.TryGetValue(id, out review))) continue;

            var action = UserActionMapper.MapToDto(wait);
            string? rule = wait.Metadata?.TryGetValue("actorRule", out var configured) == true
                ? configured : action.EventName switch
                {
                    "user-action:submit" or "user-action:withdraw" => "OwnerOrInitiator",
                    "user-action:approve" or "user-action:reject" or "user-action:return" => "Reviewer",
                    _ => null
                };
            bool allowed = rule switch
            {
                "Owner" => document.OwnerUserId == actor,
                "Initiator" => document.InitiatorUserId == actor,
                "OwnerOrInitiator" => document.OwnerUserId == actor || document.InitiatorUserId == actor,
                "Reviewer" => review?.AssigneeUserId == actor,
                { Length: > 11 } when rule.StartsWith("Permission:", StringComparison.Ordinal) =>
                    await permissions.HasPermissionAsync(actor.ToString(), rule[11..], ct).ConfigureAwait(false),
                _ => false
            };
            if (allowed && action.EventName is not null)
            {
                targets.Add(new(review?.Id, wait.Id, action with { AssignmentRefId = review?.ReferenceId }));
            }
        }
        // A client must be able to select exactly one bookmark with the public key.
        return targets.GroupBy(t => (t.Action.AssignmentRefId, t.Action.EventName))
            .Where(group => group.Count() == 1).Select(group => group.Single()).ToArray();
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
        var current = await VisibleAsync(command.InstanceId, ct).ConfigureAwait(false);
        if (!current.Any(t => t.BookmarkId == target.BookmarkId && t.TaskId == target.TaskId &&
            t.Action.AssignmentRefId == command.AssignmentRefId && t.Action.EventName == target.Action.EventName)) return false;

        if (target.TaskId is null)
        {
            return await resumer.ResumeAsync(target.BookmarkId, input, ct).ConfigureAwait(false) is not null;
        }

        // Elsa may update the parent in another scope during resume. Track only the
        // assignment so the next status read cannot reuse an outdated document.
        var task = await db.WorkflowTaskAssignments.AsNoTracking().AwaitingAction()
            .Include(a => a.WorkflowTask)
            .SingleOrDefaultAsync(t => t.Id == target.TaskId && t.InstanceId == command.InstanceId, ct).ConfigureAwait(false);
        if (task is null)
        {
            return false;
        }

        db.Entry(task).State = EntityState.Unchanged;
        task.Claim(attempt, action, user.GetUserId());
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
        if (instance is null)
        {
            throw new InvalidOperationException("Cannot confirm workflow state after resuming task.");
        }

        bool accepted = instance.WorkflowState.Properties.ContainsKey($"task-response:{task.Id}");
        if (accepted)
        {
            task.Complete();
            db.UserActionLogs.Add(UserActionLog.Lifecycle(task, "Completed", attempt));
        }
        else if (result is null)
        {
            task.Release();
        }

        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Cancellation or the worker can record this same receipt first.
            db.ChangeTracker.Clear();
            return accepted && await db.WorkflowTaskAssignments.AsNoTracking().AnyAsync(t =>
                t.Id == target.TaskId && t.Status == "Completed" && t.ActionTaken == action, ct).ConfigureAwait(false);
        }
        return accepted;
    }
}
