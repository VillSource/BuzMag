using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Specifications;

internal sealed class TaskListRow
{
    public required WorkflowTask Document { get; init; }
    public WorkflowTaskAssignment? Review { get; init; }
}

internal static class TaskListQueries
{
    internal static IQueryable<TaskListRow> Inbox(WorkflowsDbContext db, Guid actor) =>
        db.WorkflowTaskAssignments.AsNoTracking().AwaitingAction()
            .Where(review => review.AssigneeUserId == actor)
            .Select(review => new TaskListRow { Document = review.WorkflowTask, Review = review });

    // My Tasks includes submissions before the first review. Prefer an open
    // review, then the latest decision, with stable ordering for parallel steps.
    internal static IQueryable<TaskListRow> Submissions(WorkflowsDbContext db, Guid actor) =>
        from document in db.WorkflowTasks.AsNoTracking()
        where document.OwnerUserId == actor || document.InitiatorUserId == actor
        from review in db.WorkflowTaskAssignments.AsNoTracking()
            .Where(a => a.WorkflowTaskId == document.Id && a.InstanceId == document.InstanceId)
            .OrderByDescending(a => a.ClosedAtUtc == null)
            .ThenByDescending(a => a.Status == "Completed")
            .ThenByDescending(a => a.ClosedAtUtc)
            .ThenByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Take(1).DefaultIfEmpty()
        select new TaskListRow { Document = document, Review = review };
}
