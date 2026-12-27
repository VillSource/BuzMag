using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Query to list pending Elsa bookmarks waiting for a BuzMag user action.
/// </summary>
public sealed record ListUserActionsQuery(
    string InstanceId) : IQuery<IReadOnlyList<PendingUserActionDto>>;
