using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Specifications;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Queries;

internal static class WorkflowTaskMappings
{
    internal static IQueryable<WorkflowTaskDto> ToTaskDtos(this IQueryable<TaskListRow> rows, bool inbox) =>
        from row in rows
        let task = row.Document
        let review = row.Review
        select new WorkflowTaskDto(
            task.ReferenceId, task.InstanceId, task.DefinitionId, task.WorkflowVersion,
            review != null ? review.ReferenceId : null,
            review != null ? review.ActivityExecutionId : null,
            task.CorrelationId, task.SourceName, task.ObjectType,
            (review != null ? review.DocumentIdOverride : null) ?? task.DocumentId,
            (review != null ? review.DocumentNumberOverride : null) ?? task.DocumentNumber,
            (review != null ? review.TitleOverride : null) ?? task.Title,
            review != null ? review.SourceUrl : null,
            review != null ? review.DocumentSnapshot : null,
            task.OwnerUserId, task.InitiatorUserId,
            review != null ? review.AssigneeUserId : null,
            review != null ? review.Message : null,
            task.ExecutionStatus, review != null ? review.Status : null, task.Status,
            task.Assignments.Count(a => a.InstanceId == task.InstanceId && a.Status == "Pending"),
            review != null ? review.ActionTaken : null,
            review != null ? review.CompletedByUserId : null,
            task.CancellationReason ?? (review != null ? review.CancellationReason : null),
            task.CreatedAtUtc, inbox && review != null ? review.ClosedAtUtc : task.FinishedAtUtc);
}
