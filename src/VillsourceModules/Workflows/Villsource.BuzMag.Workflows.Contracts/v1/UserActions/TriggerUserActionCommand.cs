using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Request body for triggering a <c>UserActionEvent</c> or <c>CustomUserActionEvent</c> activity
/// in a running workflow instance. Built-in names (Submit, Approve, Reject, Withdrawn, Return)
/// target <c>user-action:&lt;action&gt;</c>; any other name targets <c>user-action:custom:&lt;action&gt;</c>.
/// </summary>
public sealed record TriggerUserActionRequest(
    [property: Required, StringLength(256, MinimumLength = 1), Description("Workflow instance ID from the task or workflow.")]
    string InstanceId,
    [property: Required, StringLength(128, MinimumLength = 1), Description("Action returned by ListWorkflowUserActions, including custom actions.")]
    string Action,
    [property: Description("Optional JSON value passed to the workflow.")]
    object? Payload = null,
    [property: Description("Optional additional key-value pairs for this action.")]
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
    [property: Description("True when Elsa accepted this action. This does not indicate that the whole workflow has finished.")]
    bool Dispatched);
