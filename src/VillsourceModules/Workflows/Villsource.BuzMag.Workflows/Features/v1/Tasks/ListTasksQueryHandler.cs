using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Framework.Web.Validation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Data;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks;

public sealed class ListTasksQueryValidator : AbstractValidator<ListTasksQuery>
{
    public ListTasksQueryValidator()
    {
        Include(new PagedQueryValidator<ListTasksQuery>());
        RuleFor(q => q.PageNumber).LessThanOrEqualTo(int.MaxValue / 100);
        RuleFor(q => q.Status).Must(s => s is null || ListTasksQuery.AllowedStatuses.Contains(s, StringComparer.Ordinal));
    }
}

public sealed class ListTasksQueryHandler(WorkflowsDbContext db, ICurrentUser user)
    : IQueryHandler<ListTasksQuery, PagedResponse<WorkflowTaskDto>>
{
    public async ValueTask<PagedResponse<WorkflowTaskDto>> Handle(ListTasksQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        Guid id = user.GetUserId();
        if (id == Guid.Empty) throw new UnauthorizedException("Missing user identity.");

        var documents = db.Tasks.AsNoTracking();
        var steps = db.Assignments.AsNoTracking();
        var rows = query.AwaitingAction
            ? from d in documents
              join a in steps on d.Id equals a.DocumentTaskId
              where a.AssigneeUserId == id && a.Status == "Pending" && a.ReadyAtUtc != null && a.AttemptId == null
              select new { Document = d, Step = (WorkflowTask?)a }
            : from d in documents
              where d.OwnerUserId == id || d.InitiatorUserId == id
              from a in steps.Where(a => a.DocumentTaskId == d.Id)
                  .OrderByDescending(a => a.ClosedAtUtc == null)
                  .ThenByDescending(a => a.Status != "Pending").ThenByDescending(a => a.ClosedAtUtc)
                  .ThenByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id).Take(1).DefaultIfEmpty()
              select new { Document = d, Step = (WorkflowTask?)a };

        var results = from row in rows
                      let d = row.Document
                      let a = row.Step
                      let decision = a != null ? a.Status : "Pending"
                      let status = d.CancelledAtUtc != null ? "Cancelled" : decision
                      where query.Status == null || status == query.Status
                      orderby d.CreatedAtUtc descending, d.Id descending, (a != null ? a.Id : Guid.Empty) descending
                      select new WorkflowTaskDto(d.Id, a != null ? a.InstanceId : d.InstanceId,
                          a != null ? a.DefinitionId : d.DefinitionId, a != null ? a.WorkflowVersion : d.WorkflowVersion,
                          a != null ? a.Id : null, a != null ? a.ActivityExecutionId : null,
                          d.CorrelationId, d.SourceName, d.ObjectType, a != null ? a.DocumentId : d.DocumentId,
                          a != null ? a.DocumentNumber : d.DocumentNumber, a != null ? a.Title : d.Title,
                          a != null ? a.SourceUrl : null, a != null ? a.DocumentSnapshot : null,
                          d.OwnerUserId, d.InitiatorUserId, a != null ? a.AssigneeUserId : null,
                          a != null ? a.Message : null, status, d.Status, a != null ? a.ActionTaken : null,
                          a != null ? a.CompletedByUserId : null, d.CancellationReason ?? (a != null ? a.CancellationReason : null),
                          d.CreatedAtUtc, d.CancelledAtUtc ?? (a != null && a.Status != "Pending" ? a.ClosedAtUtc : null));
        return await results.ToPagedResponseAsync(query, cancellationToken).ConfigureAwait(false);
    }
}
