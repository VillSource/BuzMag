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
/// Dispatches a user action stimulus to the targeted Elsa <see cref="UserActionEvent"/> activity.
/// </summary>
public sealed partial class TriggerUserActionCommandHandler(
    IStimulusSender stimulusSender,
    IBookmarkStore bookmarkStore,
    IStimulusHasher stimulusHasher,
    ILogger<TriggerUserActionCommandHandler> logger,
    ITaskActions tasks)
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
        var matches = await tasks.ResolveAsync(command.InstanceId, eventName, cancellationToken).ConfigureAwait(false);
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
                response = await DispatchAsync(command, eventName, resolvedAction, cancellationToken).ConfigureAwait(false);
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

    private async ValueTask<TriggerUserActionResponse> DispatchAsync(
        TriggerUserActionCommand command, string eventName, string resolvedAction, CancellationToken cancellationToken)
    {
        string activityTypeName = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();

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

        if (bookmark is null || bookmark.Metadata?.ContainsKey("taskId") == true)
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

        LogDispatchingUserAction(
            logger,
            activityTypeName,
            eventName,
            resolvedAction,
            command.InstanceId);

        var metadata = new StimulusMetadata
        {
            WorkflowInstanceId = command.InstanceId,
            Input = CreateInput(command, resolvedAction)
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
