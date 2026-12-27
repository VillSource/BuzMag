using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Queries;

public sealed class ListTasksQueryHandler(WorkflowsDbContext db, ICurrentUser user)
    : IQueryHandler<ListTasksQuery, PagedResponse<WorkflowTaskDto>>
{
    public async ValueTask<PagedResponse<WorkflowTaskDto>> Handle(ListTasksQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        Guid id = user.GetUserId();
        if (id == Guid.Empty)
        {
            throw new UnauthorizedException("Missing user identity.");
        }

        var documents = db.Tasks.AsNoTracking();
        var steps = db.Assignments.AsNoTracking();
        var rows = query.AwaitingAction
            ? from d in documents
              join a in steps on d.Id equals a.DocumentTaskId
              where d.ExecutionStatus == "Running" && d.InstanceId == a.InstanceId && a.AssigneeUserId == id && a.Status == "Pending" && a.ReadyAtUtc != null && a.AttemptId == null
              select new { Document = d, Step = (WorkflowTask?)a }
            : from d in documents
              where d.OwnerUserId == id || d.InitiatorUserId == id
              from a in steps.Where(a => a.DocumentTaskId == d.Id && a.InstanceId == d.InstanceId)
                  .OrderByDescending(a => a.ClosedAtUtc == null)
                  .ThenByDescending(a => a.Status == "Completed").ThenByDescending(a => a.ClosedAtUtc)
                  .ThenByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id).Take(1).DefaultIfEmpty()
              select new { Document = d, Step = (WorkflowTask?)a };

        var results = from row in rows
                      let d = row.Document
                      let a = row.Step
                      where query.Status == null || d.ExecutionStatus == query.Status
                      orderby d.CreatedAtUtc descending, d.Id descending, (a != null ? a.Id : Guid.Empty) descending
                      select new WorkflowTaskDto(d.ReferenceId, a != null ? a.InstanceId : d.InstanceId,
                          a != null ? a.DefinitionId : d.DefinitionId, a != null ? a.WorkflowVersion : d.WorkflowVersion,
                          a != null ? a.ReferenceId : null, a != null ? a.ActivityExecutionId : null,
                          d.CorrelationId, d.SourceName, d.ObjectType, a != null ? a.DocumentId : d.DocumentId,
                          a != null ? a.DocumentNumber : d.DocumentNumber, a != null ? a.Title : d.Title,
                          a != null ? a.SourceUrl : null, a != null ? a.DocumentSnapshot : null,
                          d.OwnerUserId, d.InitiatorUserId, a != null ? a.AssigneeUserId : null,
                          a != null ? a.Message : null, d.ExecutionStatus, a != null ? a.Status : null, d.Status,
                          steps.Count(s => s.DocumentTaskId == d.Id && s.InstanceId == d.InstanceId && s.Status == "Pending"), a != null ? a.ActionTaken : null,
                          a != null ? a.CompletedByUserId : null, d.CancellationReason ?? (a != null ? a.CancellationReason : null),
                          d.CreatedAtUtc, query.AwaitingAction && a != null ? a.ClosedAtUtc : d.FinishedAtUtc);
        return await results.ToPagedResponseAsync(query, cancellationToken).ConfigureAwait(false);
    }
}
