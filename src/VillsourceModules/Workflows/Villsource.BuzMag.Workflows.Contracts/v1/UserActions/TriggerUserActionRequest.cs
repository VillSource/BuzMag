using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Request body for triggering a <c>UserActionEvent</c> or <c>CustomUserActionEvent</c> activity
/// in a running workflow instance. Built-in names (Submit, Approve, Reject, Withdraw, Return)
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
    Dictionary<string, object?>? Metadata = null,
    [property: Description("Required for an assigned review. Use the assignmentRefId from the selected action.")]
    string? AssignmentRefId = null);
