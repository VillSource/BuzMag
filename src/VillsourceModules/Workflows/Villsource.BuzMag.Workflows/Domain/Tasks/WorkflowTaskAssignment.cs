using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Domain.Tasks;

public sealed class WorkflowTaskAssignment
{
    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid WorkflowTaskId { get; private set; }
    public required WorkflowTask WorkflowTask
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
            WorkflowTaskId = value.Id;
        }
    }

    // A standalone task can be reused across instances. Keep the original Elsa binding.
    public required string InstanceId { get; init; }
    public required string ActivityExecutionId { get; init; }

    // Only store values explicitly different from the submitted document.
    public string? DocumentIdOverride { get; init; }
    public string? DocumentNumberOverride { get; init; }
    public string? TitleOverride { get; init; }
    public string? SourceUrl { get; init; }
    public string? DocumentSnapshot { get; init; }
    public string? Message { get; init; }
    public required Guid AssigneeUserId { get; init; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
    public string Status { get; private set; } = "Pending";
    public DateTime? ReadyAtUtc { get; private set; }
    public DateTime? NotifiedAtUtc { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public Guid? CompletedByUserId { get; private set; }
    public string? ActionTaken { get; private set; }
    public string? CancellationReason { get; private set; }
    public Guid? ClaimedByUserId { get; private set; }
    public Guid? AttemptId { get; private set; }
    public DateTime? ClaimedAtUtc { get; private set; }
    public string? ClaimedAction { get; private set; }
    public int Revision { get; private set; }

    internal void Ready()
    {
        ReadyAtUtc = DateTime.UtcNow;
        Revision++;
    }

    internal void Notified()
    {
        NotifiedAtUtc = DateTime.UtcNow;
        Revision++;
    }

    internal void Claim(Guid attempt, string action, Guid actor)
    {
        if (Status != "Pending" || AttemptId.HasValue || !ReadyAtUtc.HasValue)
        {
            throw new InvalidOperationException("Task is unavailable.");
        }
        AttemptId = attempt;
        ClaimedByUserId = actor;
        ClaimedAtUtc = DateTime.UtcNow;
        ClaimedAction = action;
        Revision++;
    }

    internal void Release()
    {
        AttemptId = null;
        ClaimedByUserId = null;
        ClaimedAtUtc = null;
        ClaimedAction = null;
        Revision++;
    }

    internal void Complete()
    {
        if (AttemptId is null || Status != "Pending")
        {
            throw new InvalidOperationException("No pending claim.");
        }
        ActionTaken = ClaimedAction;
        CompletedByUserId = ClaimedByUserId ?? AssigneeUserId;
        ClosedAtUtc = DateTime.UtcNow;
        Status = "Completed";
        Release();
    }

    // The workflow stopped waiting without a decision. Preserve its business status.
    internal void RetireWait()
    {
        Status = "Superseded";
        CancellationReason = "Workflow stopped waiting for this decision";
        ReadyAtUtc = null;
        ClosedAtUtc = DateTime.UtcNow;
        Revision++;
    }

    internal void Cancel(string reason)
    {
        if (Status != "Pending" || AttemptId.HasValue)
        {
            throw new InvalidOperationException("Cannot cancel a closed or claimed task.");
        }
        CancellationReason = reason;
        Status = "Cancelled";
        ClosedAtUtc = DateTime.UtcNow;
        Revision++;
    }
}
