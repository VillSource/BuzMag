using System.ComponentModel;
using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Query to list pending Elsa bookmarks waiting for a BuzMag user action.
/// </summary>
public sealed record ListUserActionsQuery(
    string InstanceId) : IQuery<IReadOnlyList<PendingUserActionDto>>;

/// <summary>
/// Represents a bookmark waiting for a <c>UserActionEvent</c> or <c>CustomUserActionEvent</c>.
/// </summary>
public sealed record PendingUserActionDto(
    [property: Description("Distinct Elsa event name, such as user-action:approve.")]
    string? EventName,
    [property: Description("Action value to send to TriggerWorkflowUserAction.")]
    string? Action,
    [property: Description("Optional UI configuration, such as icon, color or comment requirements.")]
    Dictionary<string, object?>? Metadata);
