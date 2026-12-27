using Elsa.Workflows.Runtime.Activities;
using Mediator;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Services;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Commands;

/// <summary>
/// Dispatches a user action stimulus to the targeted Elsa <see cref="UserActionEvent"/> activity.
/// </summary>
public sealed class TriggerUserActionCommandHandler(ITaskActions tasks)
    : ICommandHandler<TriggerUserActionCommand, TriggerUserActionResponse>
{
    public async ValueTask<TriggerUserActionResponse> Handle(
        TriggerUserActionCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var (_, eventName, resolvedAction) =
            WorkflowActivityConstants.ResolveUserActionTarget(command.Action);

        Guid attempt = Guid.CreateVersion7();
        var targets = await tasks.VisibleAsync(command.InstanceId, cancellationToken).ConfigureAwait(false);
        var matches = targets.Where(t => t.Action.EventName == eventName &&
            t.Action.AssignmentRefId == command.AssignmentRefId).ToArray();
        Guid? taskId = matches.Length == 1 ? matches[0].TaskId : null;
        await tasks.RecordAsync(command, taskId, attempt, eventName, "Attempt", null, cancellationToken).ConfigureAwait(false);
        TriggerUserActionResponse response;
        try
        {
            if (matches.Length > 1)
            {
                await tasks.RecordAsync(command, null, attempt, eventName, "Failed", "AmbiguousAssignment", cancellationToken)
                    .ConfigureAwait(false);
                return new(eventName, command.InstanceId, resolvedAction, false);
            }

            if (matches.Length == 1)
            {
                bool matched = await tasks.ResumeAsync(command, matches[0], attempt, resolvedAction,
                    CreateInput(command, resolvedAction), cancellationToken).ConfigureAwait(false);
                response = new(eventName, command.InstanceId, resolvedAction, matched);
            }
            else
            {
                response = new(eventName, command.InstanceId, resolvedAction, false);
            }
        }
        catch (Exception error)
        {
            await tasks.RecordAsync(command, taskId, attempt, eventName, "Failed", error.GetType().Name, cancellationToken).ConfigureAwait(false);
            throw;
        }

        await tasks.RecordAsync(command, taskId, attempt, eventName, response.Dispatched ? "Succeeded" : "Failed",
            response.Dispatched ? null : "NoMatchingWait", cancellationToken).ConfigureAwait(false);
        return response;
    }

    private static Dictionary<string, object> CreateInput(TriggerUserActionCommand command, string action) => new()
    {
        [Event.EventInputWorkflowInputKey] = new UserActionEventPayload(action, command.Payload, command.Metadata)
    };

    private sealed record UserActionEventPayload(
        string Action,
        object? Payload,
        Dictionary<string, object?>? Metadata);
}
