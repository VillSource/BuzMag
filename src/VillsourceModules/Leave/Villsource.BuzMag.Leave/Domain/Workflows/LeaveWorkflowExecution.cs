using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.Workflows;

public sealed class LeaveWorkflowExecution : BaseEntity<Guid>
{
    private LeaveWorkflowExecution() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid LeaveRequestId { get; private set; }
    public int AttemptNumber { get; private set; }
    public string WorkflowDefinitionId { get; private set; } = default!;
    public int? WorkflowVersion { get; private set; }
    public string? WorkflowInstanceId { get; private set; }
    public string CorrelationId { get; private set; } = default!;
    public string InputPayloadJson { get; private set; } = default!;
    public string? SubmittedBy { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public WorkflowDispatchStatus DispatchStatus { get; private set; } = WorkflowDispatchStatus.Pending;
    public string? ErrorMessage { get; private set; }

    public static LeaveWorkflowExecution Create(
        Guid leaveRequestId,
        int attemptNumber,
        string workflowDefinitionId,
        string correlationId,
        string inputPayloadJson,
        string? submittedBy = null,
        DateTimeOffset? submittedAt = null)
    {
        if (leaveRequestId == Guid.Empty)
        {
            throw new ArgumentException("LeaveRequestId is required.", nameof(leaveRequestId));
        }

        if (attemptNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptNumber), "AttemptNumber must be greater than zero.");
        }

        return new LeaveWorkflowExecution
        {
            Id = Guid.CreateVersion7(),
            LeaveRequestId = leaveRequestId,
            AttemptNumber = attemptNumber,
            WorkflowDefinitionId = LeaveRules.NormalizeRequiredText(workflowDefinitionId, nameof(workflowDefinitionId), LeaveRules.MaxWorkflowDefinitionIdLength),
            CorrelationId = LeaveRules.NormalizeRequiredText(correlationId, nameof(correlationId), LeaveRules.MaxCorrelationIdLength),
            InputPayloadJson = inputPayloadJson ?? "{}",
            SubmittedBy = LeaveRules.NormalizeOptionalText(submittedBy, LeaveRules.MaxActorIdLength, nameof(submittedBy)),
            SubmittedAt = submittedAt ?? DateTimeOffset.UtcNow,
            DispatchStatus = WorkflowDispatchStatus.Pending
        };
    }

    public void MarkDispatched(string workflowInstanceId, int workflowVersion)
    {
        WorkflowInstanceId = LeaveRules.NormalizeRequiredText(workflowInstanceId, nameof(workflowInstanceId), LeaveRules.MaxWorkflowInstanceIdLength);
        WorkflowVersion = workflowVersion;
        DispatchStatus = WorkflowDispatchStatus.Dispatched;
        ErrorMessage = null;
    }

    public void MarkFailed(string errorMessage)
    {
        DispatchStatus = WorkflowDispatchStatus.Failed;
        ErrorMessage = LeaveRules.NormalizeOptionalText(errorMessage, LeaveRules.MaxErrorMessageLength, nameof(errorMessage));
    }
}
