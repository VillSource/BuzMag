using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Events;
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

public sealed class CancelLeaveRequestCommandValidator : AbstractValidator<CancelLeaveRequestCommand>
{
    public CancelLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestRefId).NotEmpty();
        RuleFor(x => x.ActorId).MaximumLength(LeaveRules.MaxActorIdLength);
        RuleFor(x => x.Reason).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class CancelLeaveRequestCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceTransactionCoordinator transactionCoordinator,
    ILeaveIntegrationEventPublisher eventPublisher,
    IApprovalService? approvalService = null)
    : ICommandHandler<CancelLeaveRequestCommand, LeaveOutcomeResultDto>
{
    public async ValueTask<LeaveOutcomeResultDto> Handle(
        CancelLeaveRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await transactionCoordinator.ExecuteForRequestAsync(
            command.LeaveRequestRefId,
            includeDays: false,
            (request, tenantId, ct) => CancelCoreAsync(request, tenantId, command.ActorId, command.Reason, ct),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<LeaveOutcomeResultDto> CancelCoreAsync(
        LeaveRequest request,
        string? tenantId,
        string? actorId,
        string? reason,
        CancellationToken cancellationToken)
    {
        CancellationDisposition disposition = request.EvaluateCancellation();
        if (disposition is CancellationDisposition.AlreadyCancelled or CancellationDisposition.CannotCancelRejected)
        {
            string message = disposition == CancellationDisposition.AlreadyCancelled
                ? "Already cancelled."
                : "Cannot cancel a rejected request.";
            return new LeaveOutcomeResultDto(request.ReferenceId.Value, request.Status.Key, false, message);
        }

        WorkflowInstanceKey? activeWorkflowInstanceId = request.CurrentWorkflowInstanceId;
        await ReverseBalanceIfNeededAsync(request, disposition, actorId, reason, cancellationToken)
            .ConfigureAwait(false);

        request.MarkCancelled("CANCELLED");
        await transactionCoordinator.SaveChangesWithConcurrencyGuardAsync(cancellationToken).ConfigureAwait(false);

        await eventPublisher.PublishCancelledAsync(request, tenantId, activeWorkflowInstanceId, reason, cancellationToken)
            .ConfigureAwait(false);
        await CancelExternalApprovalAsync(request.DocumentKey, actorId, reason, cancellationToken)
            .ConfigureAwait(false);

        return new LeaveOutcomeResultDto(request.ReferenceId.Value, request.Status.Key, true, "Leave request cancelled.");
    }

    private async Task ReverseBalanceIfNeededAsync(
        LeaveRequest request,
        CancellationDisposition disposition,
        string? actorId,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (disposition == CancellationDisposition.CancelDraftOrReturned)
        {
            return;
        }

        LeaveBalance balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == request.EmployeeRefId
                     && x.LeaveTypeId == request.LeaveTypeId
                     && x.PolicyYear == request.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave balance for request '{request.RequestNo.Value}' was not found.");

        LeaveLedgerEntry entry = disposition == CancellationDisposition.ReleaseSubmittedReservation
            ? balance.Release(
                request.TotalUnits,
                request.Id,
                $"Released on cancellation of leave request {request.RequestNo.Value}.",
                reason,
                actorId)
            : balance.RefundUsed(request.TotalUnits, request.Id, request.RequestNo, reason, actorId);

        await dbContext.LeaveLedgerEntries.AddAsync(entry, cancellationToken).ConfigureAwait(false);
    }

    private async Task CancelExternalApprovalAsync(
        string documentKey,
        string? actorId,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (approvalService is null)
        {
            return;
        }

        await approvalService.CancelBySourceAsync(
            LeaveModuleConstants.ModuleName,
            LeaveModuleConstants.LeaveRequestDocumentTypeCode,
            documentKey,
            actorId,
            reason,
            cancellationToken).ConfigureAwait(false);
    }
}
