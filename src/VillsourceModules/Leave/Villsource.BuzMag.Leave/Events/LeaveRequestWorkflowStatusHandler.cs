using System.Text.Json;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Leave.Contracts.Constants;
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
    private static readonly string[] ActorContextKeys = ["actorId", "approvedBy", "updatedBy"];
    private static readonly string[] ReasonContextKeys = ["reason", "comment", "remark"];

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

        string? actorId = ExtractContextString(integrationEvent.Context, ActorContextKeys);
        string? reason = ExtractContextString(integrationEvent.Context, ReasonContextKeys);
        string normalizedStatus = integrationEvent.Status.Trim();

        if (MatchesStatus(normalizedStatus, nameof(WorkflowStatusType.Approved), "Approve"))
        {
            await sender.Send(
                new ApproveLeaveRequestCommand(
                    leaveRequestRefId,
                    integrationEvent.WorkflowInstanceId,
                    actorId,
                    reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(normalizedStatus, nameof(WorkflowStatusType.Rejected), "Reject"))
        {
            await sender.Send(
                new RejectLeaveRequestCommand(
                    leaveRequestRefId,
                    integrationEvent.WorkflowInstanceId,
                    actorId,
                    reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(normalizedStatus, nameof(WorkflowStatusType.Returned), "Return"))
        {
            await sender.Send(
                new ReturnLeaveRequestCommand(
                    leaveRequestRefId,
                    integrationEvent.WorkflowInstanceId,
                    actorId,
                    reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(
                     normalizedStatus,
                     nameof(WorkflowStatusType.Cancelled),
                     nameof(WorkflowStatusType.Withdrawn),
                     "Cancel",
                     "Canceled"))
        {
            await sender.Send(
                new CancelLeaveRequestCommand(
                    leaveRequestRefId,
                    actorId,
                    reason),
                ct).ConfigureAwait(false);
        }
        else if (MatchesStatus(normalizedStatus, nameof(WorkflowStatusType.Submitted), "Submit"))
        {
            // Leave request is already marked SUBMITTED during dispatch.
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
        // An earlier attempt may still deliver a cancellation after resubmission.
        // Multiple attempts can share the same correlationId (document number), so validate against the latest attempt.
        var execution = await dbContext.LeaveWorkflowExecutions.AsNoTracking()
            .Where(x => x.CorrelationId == integrationEvent.CorrelationId)
            .OrderByDescending(x => x.AttemptNumber)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
        if (execution is not null)
        {
            if (execution.WorkflowInstanceId is not null && execution.WorkflowInstanceId != integrationEvent.WorkflowInstanceId)
                return null;
            return await dbContext.LeaveRequests.AsNoTracking()
                .Where(r => r.Id == execution.LeaveRequestId &&
                    (r.CurrentWorkflowInstanceId == null || r.CurrentWorkflowInstanceId == integrationEvent.WorkflowInstanceId) &&
                    !dbContext.LeaveWorkflowExecutions.Any(e => e.LeaveRequestId == r.Id && e.AttemptNumber > execution.AttemptNumber))
                .Select(r => r.ReferenceId).SingleOrDefaultAsync(ct).ConfigureAwait(false);
        }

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
            const string prefix = $"{LeaveModuleConstants.ModuleName}:{LeaveModuleConstants.LeaveRequestDocumentTypeCode}:";
            string documentKey = correlationId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? correlationId[prefix.Length..].Trim()
                : correlationId;

            string? byRefOrNo = await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => (x.ReferenceId == documentKey || x.RequestNo == documentKey) &&
                    (x.CurrentWorkflowInstanceId == null || x.CurrentWorkflowInstanceId == integrationEvent.WorkflowInstanceId))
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

    private static bool MatchesStatus(string status, params string[] candidates) =>
        Array.Exists(candidates, c => string.Equals(status, c, StringComparison.OrdinalIgnoreCase));

    private static string? ExtractContextString(JsonDocument? context, string[] keys)
    {
        if (context is null || context.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (string key in keys)
        {
            foreach (JsonProperty property in context.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, key, StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String)
                {
                    string? value = property.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value.Trim();
                    }
                }
            }
        }

        return null;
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
