using Elsa.Workflows.Helpers;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Filters;
using Mediator;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Queries;

/// <summary>
/// Lists active Elsa bookmarks waiting for a <see cref="UserActionEvent"/> on a workflow instance.
/// </summary>
public sealed class ListUserActionsQueryHandler(IBookmarkStore bookmarkStore)
    : IQueryHandler<ListUserActionsQuery, IReadOnlyList<PendingUserActionDto>>
{
    private static readonly string UserActionTypeName = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();

    public async ValueTask<IReadOnlyList<PendingUserActionDto>> Handle(
        ListUserActionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filter = new BookmarkFilter
        {
            WorkflowInstanceId = query.InstanceId,
            Name = UserActionTypeName
        };

        var bookmarks = await bookmarkStore
            .FindManyAsync(filter, cancellationToken)
            .ConfigureAwait(false);

        return bookmarks
            .OrderBy(b => b.CreatedAt)
            .ThenBy(b => b.Id, StringComparer.Ordinal)
            .Select(b => b.ToPendingUserActionDto())
            .Where(dto => !string.IsNullOrWhiteSpace(dto.EventName))
            .DistinctBy(dto => dto.EventName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
