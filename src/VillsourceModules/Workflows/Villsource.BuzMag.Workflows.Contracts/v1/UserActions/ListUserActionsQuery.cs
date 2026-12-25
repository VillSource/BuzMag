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
    string? EventName,
    string? Action,
    Dictionary<string, object?>? Metadata);
