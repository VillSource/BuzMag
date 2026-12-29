using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Specifications;

internal static class AssignmentSpecifications
{
    internal static IQueryable<WorkflowTaskAssignment> CurrentReviews(this IQueryable<WorkflowTaskAssignment> assignments) =>
        assignments.Where(a => a.WorkflowTask.ExecutionStatus == "Running" &&
            a.InstanceId == a.WorkflowTask.InstanceId && a.Status == "Pending" &&
            a.ClosedAtUtc == null && a.ReadyAtUtc != null);

    internal static IQueryable<WorkflowTaskAssignment> AwaitingAction(this IQueryable<WorkflowTaskAssignment> assignments) =>
        assignments.CurrentReviews().Where(a => a.AttemptId == null);
}
