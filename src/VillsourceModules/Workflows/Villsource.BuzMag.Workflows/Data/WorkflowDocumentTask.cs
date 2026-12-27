namespace Villsource.BuzMag.Workflows.Data;

// One submission per business key. Assignments retain their own snapshots and Elsa receipts.
public sealed class WorkflowDocumentTask
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string InstanceId { get; set; }
    public required string DefinitionId { get; set; }
    public int WorkflowVersion { get; set; }
    public required string CorrelationId { get; init; }
    public required string SourceName { get; init; }
    public required string ObjectType { get; init; }
    public required Guid OwnerUserId { get; init; }
    public required Guid InitiatorUserId { get; init; }
    public required string DocumentId { get; set; }
    public string? DocumentNumber { get; set; }
    public required string Title { get; set; }
    public Guid? AssigneeUserId { get; private set; }
    public string? Message { get; private set; }
    public string? SourceUrl { get; private set; }
    public string? DocumentSnapshot { get; private set; }
    public string? Status { get; private set; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
    public DateTime? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }

    internal void RecordStatus(string status)
    {
        if (CancelledAtUtc is null) Status = status;
    }

    internal void Assign(WorkflowTask step)
    {
        if (CancelledAtUtc.HasValue)
            throw new InvalidOperationException("Cannot assign a cancelled document.");
        if (InstanceId != step.InstanceId) Status = null;
        InstanceId = step.InstanceId;
        DefinitionId = step.DefinitionId;
        WorkflowVersion = step.WorkflowVersion;
        AssigneeUserId = step.AssigneeUserId;
        DocumentId = step.DocumentId;
        DocumentNumber = step.DocumentNumber;
        Title = step.Title;
        Message = step.Message;
        SourceUrl = step.SourceUrl;
        DocumentSnapshot = step.DocumentSnapshot;
    }

    internal UserActionLog Log(string kind) => new()
    {
        TaskId = Id, InstanceId = InstanceId, CorrelationId = CorrelationId,
        Kind = kind, Reason = CancellationReason, ActorId = kind == "Created" ? InitiatorUserId : null
    };

    internal UserActionLog Cancel(string reason)
    {
        Status = "Cancelled";
        CancellationReason = reason;
        CancelledAtUtc = DateTime.UtcNow;
        return Log("Cancelled");
    }
}
