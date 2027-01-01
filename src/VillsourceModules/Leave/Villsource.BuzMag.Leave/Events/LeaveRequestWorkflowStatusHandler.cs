using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Events;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;

namespace Villsource.BuzMag.Leave.Events;

/// <summary>
/// Consumes <see cref="ApprovalCompletedIntegrationEvent"/> messages for Leave requests
/// and delegates to the corresponding Leave workflow outcome command handler.
/// </summary>
public sealed partial class LeaveRequestWorkflowStatusHandler(
    ILeaveWorkflowCorrelationResolver correlationResolver,
    ISender sender,
    ILogger<LeaveRequestWorkflowStatusHandler> logger)
    : IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>
{
    public async Task HandleAsync(ApprovalCompletedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (!IsLeaveApprovalEvent(@event))
        {
            return;
        }

        string? leaveRequestRefId = await correlationResolver
            .ResolveLeaveRequestRefIdAsync(@event, ct)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(leaveRequestRefId))
        {
            LogLeaveRequestNotFound(
                logger,
                @event.WorkflowInstanceId,
                @event.CorrelationId,
                @event.FinalStatus.ToString());
            return;
        }

        ICommand<LeaveOutcomeResultDto>? command = BuildOutcomeCommand(@event, leaveRequestRefId);
        if (command is null)
        {
            LogUnsupportedStatus(
                logger,
                @event.FinalStatus.ToString(),
                leaveRequestRefId,
                @event.WorkflowInstanceId);
            return;
        }

        await sender.Send(command, ct).ConfigureAwait(false);
    }

    private static bool IsLeaveApprovalEvent(ApprovalCompletedIntegrationEvent @event) =>
        string.Equals(@event.DocumentSource, LeaveModuleConstants.ModuleName, StringComparison.OrdinalIgnoreCase)
        && string.Equals(@event.DocumentType, LeaveModuleConstants.LeaveRequestDocumentTypeCode, StringComparison.OrdinalIgnoreCase);

    private static ICommand<LeaveOutcomeResultDto>? BuildOutcomeCommand(
        ApprovalCompletedIntegrationEvent @event,
        string leaveRequestRefId)
    {
        string? actorId = @event.FinalActorUserId ?? @event.FinalActorPersonRefId;
        string? reason = @event.FinalComment;

        return @event.FinalStatus switch
        {
            ApprovalDocumentStatus.Approved =>
                new ApproveLeaveRequestCommand(leaveRequestRefId, @event.WorkflowInstanceId, actorId, reason),
            ApprovalDocumentStatus.Rejected =>
                new RejectLeaveRequestCommand(leaveRequestRefId, @event.WorkflowInstanceId, actorId, reason),
            ApprovalDocumentStatus.Returned =>
                new ReturnLeaveRequestCommand(leaveRequestRefId, @event.WorkflowInstanceId, actorId, reason),
            ApprovalDocumentStatus.Withdrawn or ApprovalDocumentStatus.Cancelled or ApprovalDocumentStatus.Faulted =>
                new CancelLeaveRequestCommand(leaveRequestRefId, actorId, reason),
            _ => null
        };
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Could not resolve leave request for approval completion (WorkflowInstanceId: {WorkflowInstanceId}, CorrelationId: {CorrelationId}, Status: {Status})")]
    private static partial void LogLeaveRequestNotFound(
        ILogger logger,
        string workflowInstanceId,
        string correlationId,
        string status);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Unsupported approval status '{Status}' received for leave request {LeaveRequestRefId} (WorkflowInstanceId: {WorkflowInstanceId})")]
    private static partial void LogUnsupportedStatus(
        ILogger logger,
        string status,
        string leaveRequestRefId,
        string workflowInstanceId);
}
