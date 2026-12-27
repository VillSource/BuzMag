using System.ComponentModel;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Represents a bookmark waiting for a <c>UserActionEvent</c> or <c>CustomUserActionEvent</c>.
/// </summary>
public sealed record PendingUserActionDto(
    [property: Description("Distinct Elsa event name, such as user-action:approve.")]
    string? EventName,
    [property: Description("Action value to send to TriggerWorkflowUserAction.")]
    string? Action,
    [property: Description("Optional UI configuration, such as icon, color or comment requirements.")]
    Dictionary<string, object?>? Metadata,
    string? AssignmentRefId = null);
