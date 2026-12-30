using System.ComponentModel;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Represents an awaiting <c>UserActionEvent</c> bookmark for rendering an action button in the UI.
/// </summary>
public sealed record PendingUserActionDto(
    [property: Description("Action name value, such as Approve or custom:bypass.")]
    string? ActionName,
    [property: Description("Distinct Elsa event name, such as user-action:approve.")]
    string? EventName,
    [property: Description("Optional UI rendering context from the activity metadata (e.g., icon, color, variant, requiresComment, confirmMessage, fields).")]
    Dictionary<string, object?>? Context);
