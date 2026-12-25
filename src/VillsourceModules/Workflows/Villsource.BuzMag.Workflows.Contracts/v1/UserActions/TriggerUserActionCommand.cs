using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Request body for triggering a <c>UserActionEvent</c> or <c>CustomUserActionEvent</c> activity
/// in a running workflow instance. Built-in names (Submit, Approve, Reject, Withdrawn, Return)
/// target <c>user-action:&lt;action&gt;</c>; any other name targets <c>user-action:custom:&lt;action&gt;</c>.
/// </summary>
public sealed record TriggerUserActionRequest(
    string InstanceId,
    string Action,
    object? Payload = null,
    Dictionary<string, object?>? Metadata = null);

/// <summary>
/// Command dispatched to publish a user action payload to the target Elsa user action event.
/// </summary>
public sealed record TriggerUserActionCommand(
    string InstanceId,
    string Action,
    object? Payload,
    Dictionary<string, object?>? Metadata) : ICommand<TriggerUserActionResponse>;

/// <summary>
/// Result returned after dispatching a user action event to Elsa.
/// </summary>
public sealed record TriggerUserActionResponse(
    string EventName,
    string InstanceId,
    string Action,
    bool Dispatched);
