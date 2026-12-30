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

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Commands;

/// <summary>
/// Dispatches a user action stimulus to a waiting <see cref="UserActionEvent"/> bookmark on a workflow instance.
/// </summary>
public sealed partial class TriggerUserActionCommandHandler(
    IStimulusSender stimulusSender,
    IBookmarkStore bookmarkStore,
    IStimulusHasher stimulusHasher,
    ILogger<TriggerUserActionCommandHandler> logger)
    : ICommandHandler<TriggerUserActionCommand, TriggerUserActionResponse>
{
    private static readonly string UserActionTypeName = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();

    public async ValueTask<TriggerUserActionResponse> Handle(
        TriggerUserActionCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string instanceId = command.InstanceId.Trim();
        var (_, eventName, resolvedAction) = WorkflowActivityConstants.ResolveUserActionTarget(command.Action);

        var stimulus = new EventStimulus(eventName);
        string bookmarkHash = stimulusHasher.Hash(UserActionTypeName, stimulus);

        var bookmarkFilter = new BookmarkFilter
        {
            WorkflowInstanceId = instanceId,
            Name = UserActionTypeName,
            Hash = bookmarkHash
        };

        var bookmark = await bookmarkStore
            .FindAsync(bookmarkFilter, cancellationToken)
            .ConfigureAwait(false);

        if (bookmark is null)
        {
            LogBookmarkNotFound(logger, UserActionTypeName, eventName, resolvedAction, instanceId);

            return new TriggerUserActionResponse(
                EventName: eventName,
                InstanceId: instanceId,
                Action: resolvedAction,
                Dispatched: false);
        }

        var eventPayload = new UserActionEventPayload(
            Action: resolvedAction,
            Payload: command.Payload,
            Metadata: command.Metadata);

        LogDispatchingUserAction(logger, UserActionTypeName, eventName, resolvedAction, instanceId);

        var metadata = new StimulusMetadata
        {
            WorkflowInstanceId = instanceId,
            Input = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [Event.EventInputWorkflowInputKey] = eventPayload
            }
        };

        var result = await stimulusSender
            .SendAsync(
                activityTypeName: UserActionTypeName,
                stimulus: stimulus,
                metadata: metadata,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return new TriggerUserActionResponse(
            EventName: eventName,
            InstanceId: instanceId,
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
