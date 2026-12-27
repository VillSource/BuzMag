using Mediator;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Services;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Queries;

/// <summary>
/// Lists active Elsa bookmarks waiting for a user action.
/// </summary>
public sealed class ListUserActionsQueryHandler(ITaskActions tasks)
    : IQueryHandler<ListUserActionsQuery, IReadOnlyList<PendingUserActionDto>>
{
    public async ValueTask<IReadOnlyList<PendingUserActionDto>> Handle(
        ListUserActionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var targets = await tasks.VisibleAsync(query.InstanceId, cancellationToken).ConfigureAwait(false);
        return targets.Select(target => target.Action).ToArray();
    }
}
