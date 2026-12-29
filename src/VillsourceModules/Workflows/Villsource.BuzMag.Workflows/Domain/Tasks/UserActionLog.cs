namespace Villsource.BuzMag.Workflows.Domain.Tasks;

public sealed class UserActionLog
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    public Guid? AttemptId { get; init; }
    public Guid? ActorId { get; init; }
    public required string Kind { get; init; }
    public string? InstanceId { get; init; }
    public Guid? TaskId { get; init; }
    public string? Action { get; init; }
    public string? EventName { get; init; }
    public string? Reason { get; init; }
    public string? CorrelationId { get; init; }

    internal static UserActionLog Lifecycle(WorkflowTaskAssignment task, string kind, Guid? attempt = null) => new()
    {
        TaskId = task.Id, InstanceId = task.InstanceId, ActorId = task.CompletedByUserId,
        Kind = kind, Action = task.ActionTaken, Reason = task.CancellationReason,
        AttemptId = attempt, CorrelationId = task.WorkflowTask.CorrelationId
    };
}
