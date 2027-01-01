using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.Workflows;

public sealed class LeaveWorkflowExecution : BaseEntity<LeaveWorkflowExecutionId>
{
    private LeaveWorkflowExecution() { }

    public LeaveWorkflowExecutionRefId ReferenceId { get; private set; }
    public LeaveRequestId LeaveRequestId { get; private set; }
    public int AttemptNumber { get; private set; }
    public WorkflowDefinitionKey WorkflowDefinitionId { get; private set; }
    public int? WorkflowVersion { get; private set; }
    public WorkflowInstanceKey? WorkflowInstanceId { get; private set; }
    public string CorrelationId { get; private set; } = default!;
    public string InputPayloadJson { get; private set; } = default!;
    public string? SubmittedBy { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public WorkflowDispatchStatus DispatchStatus { get; private set; } = WorkflowDispatchStatus.Pending;
    public string? ErrorMessage { get; private set; }

    public static LeaveWorkflowExecution Create(
        LeaveRequestId leaveRequestId,
        int attemptNumber,
        WorkflowDefinitionKey workflowDefinitionId,
        string correlationId,
        string inputPayloadJson,
        string? submittedBy = null,
        DateTimeOffset? submittedAt = null)
    {
        if (attemptNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptNumber), "AttemptNumber must be greater than zero.");
        }

        return new LeaveWorkflowExecution
        {
            Id = LeaveWorkflowExecutionId.NewV7(),
            ReferenceId = LeaveWorkflowExecutionRefId.Next(),
            LeaveRequestId = leaveRequestId,
            AttemptNumber = attemptNumber,
            WorkflowDefinitionId = workflowDefinitionId,
            CorrelationId = DomainText.Required(correlationId, LeaveRules.MaxCorrelationIdLength),
            InputPayloadJson = inputPayloadJson ?? "{}",
            SubmittedBy = DomainText.Optional(submittedBy, LeaveRules.MaxActorIdLength),
            SubmittedAt = submittedAt ?? DateTimeOffset.UtcNow,
            DispatchStatus = WorkflowDispatchStatus.Pending
        };
    }

    public void MarkDispatched(WorkflowInstanceKey workflowInstanceId, int workflowVersion)
    {
        WorkflowInstanceId = workflowInstanceId;
        WorkflowVersion = workflowVersion;
        DispatchStatus = WorkflowDispatchStatus.Dispatched;
        ErrorMessage = null;
    }

    public void MarkFailed(string errorMessage)
    {
        DispatchStatus = WorkflowDispatchStatus.Failed;
        ErrorMessage = DomainText.Optional(errorMessage, LeaveRules.MaxErrorMessageLength);
    }
}
