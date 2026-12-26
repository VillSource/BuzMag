using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Workflows.Contracts.Events;

namespace Villsource.BuzMag.Leave.Events;

/// <summary>
/// Consumes <see cref="WorkflowStatusUpdatedIntegrationEvent"/> messages routed to the Leave
/// direct channel (<c>UpdateWfStatus:leave:lv</c>) and delegates to the corresponding Leave
/// workflow outcome command handler.
/// </summary>
public sealed partial class LeaveRequestWorkflowStatusHandler(
    LeaveDbContext dbContext,
    ISender sender,
    ILogger<LeaveRequestWorkflowStatusHandler> logger)
    : IWorkflowStatusUpdatedConsumer
{
    public async Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent integrationEvent, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        string? leaveRequestRefId = await ResolveLeaveRequestRefIdAsync(integrationEvent, ct)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(leaveRequestRefId))
        {
            LogLeaveRequestNotFound(
                logger,
                integrationEvent.WorkflowInstanceId,
                integrationEvent.CorrelationId,
                integrationEvent.Status);
            return;
        }

        string? actorId = ExtractActorId(integrationEvent.Context);
        string normalizedStatus = integrationEvent.Status.Trim();

        if (MatchesStatus(normalizedStatus, "Approve", "Approved"))
        {
            await sender.Send(
                new ApproveLeaveRequestCommand(
                    leaveRequestRefId,
                    integrationEvent.WorkflowInstanceId,
                    actorId,
                    integrationEvent.Reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(normalizedStatus, "Reject", "Rejected"))
        {
            await sender.Send(
                new RejectLeaveRequestCommand(
                    leaveRequestRefId,
                    integrationEvent.WorkflowInstanceId,
                    actorId,
                    integrationEvent.Reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(normalizedStatus, "Return", "Returned", "Returned"))
        {
            await sender.Send(
                new ReturnLeaveRequestCommand(
                    leaveRequestRefId,
                    integrationEvent.WorkflowInstanceId,
                    actorId,
                    integrationEvent.Reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(normalizedStatus, "Cancel", "Cancelled", "Canceled", "Withdrawn"))
        {
            await sender.Send(
                new CancelLeaveRequestCommand(
                    leaveRequestRefId,
                    actorId,
                    integrationEvent.Reason),
                ct).ConfigureAwait(false);
        }
        else
        {
            LogUnsupportedStatus(
                logger,
                integrationEvent.Status,
                leaveRequestRefId,
                integrationEvent.WorkflowInstanceId);
        }
    }

    private async Task<string?> ResolveLeaveRequestRefIdAsync(
        WorkflowStatusUpdatedIntegrationEvent integrationEvent,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(integrationEvent.WorkflowInstanceId))
        {
            string? byInstance = await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => x.CurrentWorkflowInstanceId == integrationEvent.WorkflowInstanceId)
                .Select(x => x.ReferenceId)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(byInstance))
            {
                return byInstance;
            }
        }

        if (!string.IsNullOrWhiteSpace(integrationEvent.CorrelationId))
        {
            string correlationId = integrationEvent.CorrelationId.Trim();

            string? byExecution = await dbContext.LeaveWorkflowExecutions
                .AsNoTracking()
                .Where(x => x.CorrelationId == correlationId)
                .OrderByDescending(x => x.AttemptNumber)
                .Join(
                    dbContext.LeaveRequests.AsNoTracking(),
                    exec => exec.LeaveRequestId,
                    req => req.Id,
                    (_, req) => req.ReferenceId)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(byExecution))
            {
                return byExecution;
            }

            string? byRefOrNo = await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => x.ReferenceId == correlationId || x.RequestNo == correlationId)
                .Select(x => x.ReferenceId)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(byRefOrNo))
            {
                return byRefOrNo;
            }
        }

        return null;
    }

    private static readonly string[] ActorContextKeys = ["actorId", "approvedBy", "updatedBy"];

    private static bool MatchesStatus(string status, params string[] candidates) =>
        Array.Exists(candidates, c => string.Equals(status, c, StringComparison.OrdinalIgnoreCase));

    private static string? ExtractActorId(IReadOnlyDictionary<string, object?>? context)
    {
        if (context is null)
        {
            return null;
        }

        return ActorContextKeys
            .Select(key => context.TryGetValue(key, out object? value) ? value as string : null)
            .FirstOrDefault(actor => !string.IsNullOrWhiteSpace(actor))
            ?.Trim();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Could not resolve leave request for workflow status update (WorkflowInstanceId: {WorkflowInstanceId}, CorrelationId: {CorrelationId}, Status: {Status})")]
    private static partial void LogLeaveRequestNotFound(
        ILogger logger,
        string workflowInstanceId,
        string correlationId,
        string status);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Unsupported workflow status '{Status}' received for leave request {LeaveRequestRefId} (WorkflowInstanceId: {WorkflowInstanceId})")]
    private static partial void LogUnsupportedStatus(
        ILogger logger,
        string status,
        string leaveRequestRefId,
        string workflowInstanceId);
}
