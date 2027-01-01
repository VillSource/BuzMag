using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Events;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Events;

public interface ILeaveWorkflowCorrelationResolver
{
    Task<string?> ResolveLeaveRequestRefIdAsync(
        ApprovalCompletedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default);
}

public sealed class LeaveWorkflowCorrelationResolver(LeaveDbContext dbContext) : ILeaveWorkflowCorrelationResolver
{
    public async Task<string?> ResolveLeaveRequestRefIdAsync(
        ApprovalCompletedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        WorkflowInstanceKey? workflowInstance = WorkflowInstanceKey.TryFrom(
            integrationEvent.WorkflowInstanceId ?? string.Empty,
            out var parsedInstance)
            ? parsedInstance
            : null;

        (bool handled, string? bySourceRef) = await TryResolveBySourceDocumentRefAsync(
            integrationEvent.SourceDocumentRefId,
            workflowInstance,
            cancellationToken).ConfigureAwait(false);
        if (handled)
        {
            return bySourceRef;
        }

        if (workflowInstance.HasValue)
        {
            string? byExecution = await TryResolveByExecutionAsync(workflowInstance.Value, cancellationToken)
                .ConfigureAwait(false);
            if (byExecution is not null)
            {
                return byExecution;
            }

            string? byActiveInstance = await TryResolveByActiveInstanceAsync(workflowInstance.Value, cancellationToken)
                .ConfigureAwait(false);
            if (byActiveInstance is not null)
            {
                return byActiveInstance;
            }
        }

        return await TryResolveByDocumentKeyAsync(integrationEvent.DocumentNo, workflowInstance, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<(bool Handled, string? RefId)> TryResolveBySourceDocumentRefAsync(
        string? sourceDocumentRefId,
        WorkflowInstanceKey? workflowInstance,
        CancellationToken cancellationToken)
    {
        if (!LeaveRequestRefId.TryFrom(sourceDocumentRefId ?? string.Empty, out LeaveRequestRefId sourceRefId))
        {
            return (false, null);
        }

        var match = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(r => r.ReferenceId == sourceRefId &&
                        (!r.CurrentWorkflowInstanceId.HasValue || r.CurrentWorkflowInstanceId == workflowInstance))
            .Select(r => new { r.Id, r.ReferenceId })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (match is null)
        {
            return (false, null);
        }

        bool isStale = workflowInstance.HasValue
                       && await IsSupersededAttemptAsync(match.Id, workflowInstance.Value, cancellationToken)
                           .ConfigureAwait(false);

        return (true, isStale ? null : match.ReferenceId.Value);
    }

    private async Task<bool> IsSupersededAttemptAsync(
        LeaveRequestId requestId,
        WorkflowInstanceKey workflowInstance,
        CancellationToken cancellationToken)
    {
        int? matchedAttempt = await dbContext.LeaveWorkflowExecutions
            .AsNoTracking()
            .Where(e => e.LeaveRequestId == requestId && e.WorkflowInstanceId == workflowInstance)
            .OrderByDescending(e => e.AttemptNumber)
            .Select(e => (int?)e.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!matchedAttempt.HasValue)
        {
            return false;
        }

        return await dbContext.LeaveWorkflowExecutions
            .AsNoTracking()
            .AnyAsync(e => e.LeaveRequestId == requestId && e.AttemptNumber > matchedAttempt.Value, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<string?> TryResolveByExecutionAsync(
        WorkflowInstanceKey workflowInstance,
        CancellationToken cancellationToken)
    {
        var execution = await dbContext.LeaveWorkflowExecutions
            .AsNoTracking()
            .Where(x => x.WorkflowInstanceId == workflowInstance)
            .OrderByDescending(x => x.AttemptNumber)
            .Select(x => new { x.LeaveRequestId, x.AttemptNumber })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (execution is null)
        {
            return null;
        }

        LeaveRequestRefId? refId = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(r => r.Id == execution.LeaveRequestId &&
                        (!r.CurrentWorkflowInstanceId.HasValue || r.CurrentWorkflowInstanceId == workflowInstance) &&
                        !dbContext.LeaveWorkflowExecutions.Any(e => e.LeaveRequestId == r.Id && e.AttemptNumber > execution.AttemptNumber))
            .Select(r => (LeaveRequestRefId?)r.ReferenceId)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return refId?.Value;
    }

    private async Task<string?> TryResolveByActiveInstanceAsync(
        WorkflowInstanceKey workflowInstance,
        CancellationToken cancellationToken)
    {
        LeaveRequestRefId? refId = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(x => x.CurrentWorkflowInstanceId == workflowInstance)
            .Select(x => (LeaveRequestRefId?)x.ReferenceId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return refId?.Value;
    }

    private async Task<string?> TryResolveByDocumentKeyAsync(
        string? documentNo,
        WorkflowInstanceKey? workflowInstance,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(documentNo))
        {
            return null;
        }

        bool hasRequestNo = LeaveRequestNo.TryFrom(documentNo, out LeaveRequestNo requestNo);
        bool hasRefId = LeaveRequestRefId.TryFrom(documentNo, out LeaveRequestRefId refIdKey);
        if (!hasRequestNo && !hasRefId)
        {
            return null;
        }

        LeaveRequestRefId? refId = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(x => ((hasRequestNo && x.RequestNo == requestNo) || (hasRefId && x.ReferenceId == refIdKey)) &&
                        (!x.CurrentWorkflowInstanceId.HasValue || x.CurrentWorkflowInstanceId == workflowInstance))
            .Select(x => (LeaveRequestRefId?)x.ReferenceId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return refId?.Value;
    }
}
