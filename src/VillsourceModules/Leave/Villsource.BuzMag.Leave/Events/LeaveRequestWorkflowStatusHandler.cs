using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Events;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;

namespace Villsource.BuzMag.Leave.Events;

/// <summary>
/// Consumes <see cref="ApprovalCompletedIntegrationEvent"/> messages for Leave requests
/// and delegates to the corresponding Leave workflow outcome command handler.
/// </summary>
public sealed partial class LeaveRequestWorkflowStatusHandler(
    LeaveDbContext dbContext,
    ISender sender,
    ILogger<LeaveRequestWorkflowStatusHandler> logger)
    : IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>
{
    public async Task HandleAsync(ApprovalCompletedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (!string.Equals(@event.DocumentSource, LeaveModuleConstants.ModuleName, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(@event.DocumentType, LeaveModuleConstants.LeaveRequestDocumentTypeCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? leaveRequestRefId = await ResolveLeaveRequestRefIdAsync(@event, ct)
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

        string? actorId = @event.FinalActorUserId ?? @event.FinalActorPersonRefId;
        string? reason = @event.FinalComment;

        switch (@event.FinalStatus)
        {
            case ApprovalDocumentStatus.Approved:
                await sender.Send(
                    new ApproveLeaveRequestCommand(
                        leaveRequestRefId,
                        @event.WorkflowInstanceId,
                        actorId,
                        reason),
                    ct).ConfigureAwait(false);
                break;

            case ApprovalDocumentStatus.Rejected:
                await sender.Send(
                    new RejectLeaveRequestCommand(
                        leaveRequestRefId,
                        @event.WorkflowInstanceId,
                        actorId,
                        reason),
                    ct).ConfigureAwait(false);
                break;

            case ApprovalDocumentStatus.Returned:
                await sender.Send(
                    new ReturnLeaveRequestCommand(
                        leaveRequestRefId,
                        @event.WorkflowInstanceId,
                        actorId,
                        reason),
                    ct).ConfigureAwait(false);
                break;

            case ApprovalDocumentStatus.Withdrawn:
            case ApprovalDocumentStatus.Cancelled:
            case ApprovalDocumentStatus.Faulted:
                await sender.Send(
                    new CancelLeaveRequestCommand(
                        leaveRequestRefId,
                        actorId,
                        reason),
                    ct).ConfigureAwait(false);
                break;

            default:
                LogUnsupportedStatus(
                    logger,
                    @event.FinalStatus.ToString(),
                    leaveRequestRefId,
                    @event.WorkflowInstanceId);
                break;
        }
    }

    private async Task<string?> ResolveLeaveRequestRefIdAsync(
        ApprovalCompletedIntegrationEvent @event,
        CancellationToken ct)
    {
        // Fast direct lookup by SourceDocumentRefId, guarded against stale earlier attempts.
        if (!string.IsNullOrWhiteSpace(@event.SourceDocumentRefId))
        {
            string sourceRefId = @event.SourceDocumentRefId.Trim();
            var requestMatch = await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(r => r.ReferenceId == sourceRefId &&
                            (r.CurrentWorkflowInstanceId == null || r.CurrentWorkflowInstanceId == @event.WorkflowInstanceId))
                .Select(r => new { r.Id, r.ReferenceId })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (requestMatch is not null)
            {
                int? matchedAttempt = await dbContext.LeaveWorkflowExecutions
                    .AsNoTracking()
                    .Where(e => e.LeaveRequestId == requestMatch.Id && e.WorkflowInstanceId == @event.WorkflowInstanceId)
                    .OrderByDescending(e => e.AttemptNumber)
                    .Select(e => (int?)e.AttemptNumber)
                    .FirstOrDefaultAsync(ct)
                    .ConfigureAwait(false);

                if (matchedAttempt.HasValue)
                {
                    bool hasNewerAttempt = await dbContext.LeaveWorkflowExecutions
                        .AsNoTracking()
                        .AnyAsync(
                            e => e.LeaveRequestId == requestMatch.Id && e.AttemptNumber > matchedAttempt.Value,
                            ct)
                        .ConfigureAwait(false);

                    return hasNewerAttempt ? null : requestMatch.ReferenceId;
                }

                return requestMatch.ReferenceId;
            }
        }

        // Guard against stale callbacks by checking the latest execution matching this WorkflowInstanceId or CorrelationId.
        if (!string.IsNullOrWhiteSpace(@event.WorkflowInstanceId))
        {
            var execution = await dbContext.LeaveWorkflowExecutions
                .AsNoTracking()
                .Where(x => x.WorkflowInstanceId == @event.WorkflowInstanceId)
                .OrderByDescending(x => x.AttemptNumber)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (execution is not null)
            {
                return await dbContext.LeaveRequests
                    .AsNoTracking()
                    .Where(r => r.Id == execution.LeaveRequestId &&
                                (r.CurrentWorkflowInstanceId == null || r.CurrentWorkflowInstanceId == @event.WorkflowInstanceId) &&
                                !dbContext.LeaveWorkflowExecutions.Any(e => e.LeaveRequestId == r.Id && e.AttemptNumber > execution.AttemptNumber))
                    .Select(r => r.ReferenceId)
                    .SingleOrDefaultAsync(ct)
                    .ConfigureAwait(false);
            }

            string? byInstance = await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => x.CurrentWorkflowInstanceId == @event.WorkflowInstanceId)
                .Select(x => x.ReferenceId)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(byInstance))
            {
                return byInstance;
            }
        }

        if (!string.IsNullOrWhiteSpace(@event.DocumentNo))
        {
            string documentKey = @event.DocumentNo.Trim();
            return await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => (x.RequestNo == documentKey || x.ReferenceId == documentKey) &&
                            (x.CurrentWorkflowInstanceId == null || x.CurrentWorkflowInstanceId == @event.WorkflowInstanceId))
                .Select(x => x.ReferenceId)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);
        }

        return null;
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
