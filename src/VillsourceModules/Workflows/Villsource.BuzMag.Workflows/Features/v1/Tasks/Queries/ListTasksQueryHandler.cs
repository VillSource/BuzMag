using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Specifications;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Queries;

public sealed class ListTasksQueryHandler(WorkflowsDbContext db, ICurrentUser user)
    : IQueryHandler<ListTasksQuery, PagedResponse<WorkflowTaskDto>>
{
    public async ValueTask<PagedResponse<WorkflowTaskDto>> Handle(ListTasksQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        Guid actor = user.GetUserId();
        if (actor == Guid.Empty)
        {
            throw new UnauthorizedException("Missing user identity.");
        }

        IQueryable<TaskListRow> rows = query.AwaitingAction
            ? TaskListQueries.Inbox(db, actor)
            : TaskListQueries.Submissions(db, actor);

        if (query.Status is not null)
        {
            rows = rows.Where(row => row.Document.ExecutionStatus == query.Status);
        }

        return await rows.OrderByDescending(row => row.Document.CreatedAtUtc)
            .ThenByDescending(row => row.Document.Id)
            .ThenByDescending(row => row.Review != null ? row.Review.Id : Guid.Empty)
            .ToTaskDtos(query.AwaitingAction)
            .ToPagedResponseAsync(query, cancellationToken)
            .ConfigureAwait(false);
    }
}
