using Elsa.Workflows;
using Elsa.Workflows.Helpers;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Activities;
using Elsa.Workflows.Runtime.Filters;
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
    IBookmarkStore bookmarkStore,
    IStimulusHasher stimulusHasher,
    ILogger<TriggerUserActionCommandHandler> logger)
    : ICommandHandler<TriggerUserActionCommand, TriggerUserActionResponse>
{
    public async ValueTask<TriggerUserActionResponse> Handle(
        TriggerUserActionCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var (isCustom, eventName, resolvedAction) =
            WorkflowActivityConstants.ResolveUserActionTarget(command.Action);

        string activityTypeName = isCustom
            ? ActivityTypeNameHelper.GenerateTypeName<CustomUserActionEvent>()
            : ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();

        var stimulus = new EventStimulus(eventName);
        string bookmarkHash = stimulusHasher.Hash(activityTypeName, stimulus);

        var bookmarkFilter = new BookmarkFilter
        {
            WorkflowInstanceId = command.InstanceId,
            Name = activityTypeName,
            Hash = bookmarkHash
        };

        var bookmark = await bookmarkStore
            .FindAsync(bookmarkFilter, cancellationToken)
            .ConfigureAwait(false);

        if (bookmark is null)
        {
            LogBookmarkNotFound(
                logger,
                activityTypeName,
                eventName,
                resolvedAction,
                command.InstanceId);

            return new TriggerUserActionResponse(
                EventName: eventName,
                InstanceId: command.InstanceId,
                Action: resolvedAction,
                Dispatched: false);
        }

        var eventPayload = new UserActionEventPayload(
            Action: resolvedAction,
            Payload: command.Payload,
            Metadata: command.Metadata);

        LogDispatchingUserAction(
            logger,
            activityTypeName,
            eventName,
            resolvedAction,
            command.InstanceId);

        var metadata = new StimulusMetadata
        {
            WorkflowInstanceId = command.InstanceId,
            Input = new Dictionary<string, object>
            {
                [Event.EventInputWorkflowInputKey] = eventPayload
            }
        };

        var result = await stimulusSender.SendAsync(
            activityTypeName: activityTypeName,
            stimulus: stimulus,
            metadata: metadata,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return new TriggerUserActionResponse(
            EventName: eventName,
            InstanceId: command.InstanceId,
            Action: resolvedAction,
            Dispatched: result.WorkflowInstanceResponses.Count > 0);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No matching {ActivityTypeName} bookmark found for {EventName} ({Action}) on instance {InstanceId}; skipping dispatch")]
    private static partial void LogBookmarkNotFound(
        ILogger logger,
        string activityTypeName,
        string eventName,
        string action,
        string instanceId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Dispatching {ActivityTypeName} stimulus {EventName} ({Action}) to instance {InstanceId}")]
    private static partial void LogDispatchingUserAction(
        ILogger logger,
        string activityTypeName,
        string eventName,
        string action,
        string instanceId);

    private sealed record UserActionEventPayload(
        string Action,
        object? Payload,
        Dictionary<string, object?>? Metadata);
}
