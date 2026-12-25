using Elsa.Workflows.Helpers;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Activities;
using Elsa.Workflows.Runtime.Stimuli;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

/// <summary>
/// Dispatches a user action stimulus to the targeted Elsa <see cref="UserActionEvent"/>
/// or <see cref="CustomUserActionEvent"/> activity.
/// </summary>
public sealed partial class TriggerUserActionCommandHandler(
    IStimulusSender stimulusSender,
    ILogger<TriggerUserActionCommandHandler> logger)
    : ICommandHandler<TriggerUserActionCommand, TriggerUserActionResponse>
{
    public async ValueTask<TriggerUserActionResponse> Handle(
        TriggerUserActionCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string resolvedAction = WorkflowActivityConstants.ResolveActionName(
            command.Action,
            command.CustomActionName);

        string eventName = command.Action == UserActionType.Custom
            ? WorkflowActivityConstants.BuildUserActionEventName(command.CustomActionName!)
            : WorkflowActivityConstants.BuildUserActionEventName(command.Action);

        string activityTypeName = command.Action == UserActionType.Custom
            ? ActivityTypeNameHelper.GenerateTypeName<CustomUserActionEvent>()
            : ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();

        var eventPayload = new UserActionEventPayload(
            Action: resolvedAction,
            Payload: command.Payload,
            Metadata: command.Metadata);

        LogDispatchingUserAction(
            logger,
            activityTypeName,
            eventName,
            resolvedAction,
            command.InstanceId,
            command.CorrelationId,
            command.ActivityId);

        var metadata = new StimulusMetadata
        {
            WorkflowInstanceId = command.InstanceId,
            CorrelationId = command.CorrelationId,
            ActivityInstanceId = command.ActivityId,
            Input = new Dictionary<string, object>
            {
                [Event.EventInputWorkflowInputKey] = eventPayload
            }
        };

        var result = await stimulusSender.SendAsync(
            activityTypeName: activityTypeName,
            stimulus: new EventStimulus(eventName),
            metadata: metadata,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return new TriggerUserActionResponse(
            EventName: eventName,
            InstanceId: command.InstanceId,
            CorrelationId: command.CorrelationId,
            ActivityId: command.ActivityId,
            Action: resolvedAction,
            Dispatched: result.WorkflowInstanceResponses.Count > 0);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Dispatching {ActivityTypeName} stimulus {EventName} ({Action}) to instance {InstanceId}, correlation {CorrelationId}, activity {ActivityId}")]
    private static partial void LogDispatchingUserAction(
        ILogger logger,
        string activityTypeName,
        string eventName,
        string action,
        string instanceId,
        string correlationId,
        string? activityId);

    private sealed record UserActionEventPayload(
        string Action,
        object? Payload,
        Dictionary<string, object?>? Metadata);
}
