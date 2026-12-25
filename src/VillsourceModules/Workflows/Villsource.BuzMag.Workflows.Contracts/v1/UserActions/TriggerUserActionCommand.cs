using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Request body for triggering a <c>UserActionEvent</c> activity in a running workflow instance.
/// </summary>
public sealed record TriggerUserActionRequest(
    string InstanceId,
    string CorrelationId,
    string? ActivityId = null,
    UserActionType Action = UserActionType.Submit,
    string? CustomActionName = null,
    object? Payload = null,
    Dictionary<string, object?>? Metadata = null);

/// <summary>
/// Command dispatched to publish a user action payload to the target Elsa <c>UserActionEvent</c>.
/// </summary>
public sealed record TriggerUserActionCommand(
    string InstanceId,
    string CorrelationId,
    string? ActivityId,
    UserActionType Action,
    string? CustomActionName,
    object? Payload,
    Dictionary<string, object?>? Metadata) : ICommand<TriggerUserActionResponse>;

/// <summary>
/// Result returned after dispatching a user action event to Elsa.
/// </summary>
public sealed record TriggerUserActionResponse(
    string EventName,
    string InstanceId,
    string CorrelationId,
    string? ActivityId,
    string Action,
    bool Dispatched);
