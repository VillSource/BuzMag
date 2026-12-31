using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.Events;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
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
    ILeaveBalanceLockProvider balanceLockProvider,
    IApprovalService? approvalService = null,
    IEventBus? eventBus = null)
    : ICommandHandler<CancelLeaveRequestCommand, LeaveOutcomeResultDto>
{
    public async ValueTask<LeaveOutcomeResultDto> Handle(
        CancelLeaveRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string requestRefId = command.LeaveRequestRefId.Trim();
        var lockKey = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(x => x.ReferenceId == requestRefId)
            .Select(x => new { x.Id, x.EmployeeRefId, x.LeaveTypeId, x.PolicyYear })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId}' was not found.");

        string? tenantId = dbContext.TenantInfo?.Id;
        using IDisposable balanceLock = await balanceLockProvider
            .AcquireAsync(tenantId, lockKey.EmployeeRefId, lockKey.LeaveTypeId, lockKey.PolicyYear, cancellationToken)
            .ConfigureAwait(false);

        var request = await dbContext.LeaveRequests
            .FirstOrDefaultAsync(x => x.Id == lockKey.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId}' was not found.");

        if (request.Status == LeaveRequestStatus.Cancelled)
        {
            return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, false, "Already cancelled.");
        }

        if (request.Status == LeaveRequestStatus.Rejected)
        {
            return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, false, "Cannot cancel a rejected request.");
        }

        string? activeWorkflowInstanceId = request.CurrentWorkflowInstanceId;
        var priorStatus = request.Status;

        if (priorStatus == LeaveRequestStatus.Submitted || priorStatus == LeaveRequestStatus.Approved)
        {
            var balance = await dbContext.LeaveBalances
                .FirstOrDefaultAsync(
                    x => x.EmployeeRefId == request.EmployeeRefId
                         && x.LeaveTypeId == request.LeaveTypeId
                         && x.PolicyYear == request.PolicyYear,
                    cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Leave balance for request '{request.RequestNo}' was not found.");

            if (priorStatus == LeaveRequestStatus.Submitted)
            {
                balance.Release(request.TotalUnits);
            }
            else
            {
                balance.RefundUsed(request.TotalUnits);
            }

            var releaseEntry = LeaveLedgerEntry.Create(
                balance.Id,
                LeaveLedgerTransactionType.Release,
                request.TotalUnits,
                referenceEntityId: request.Id,
                remark: command.Reason ?? $"Released on cancellation of leave request {request.RequestNo}.",
                createdBy: command.ActorId);

            await dbContext.LeaveLedgerEntries.AddAsync(releaseEntry, cancellationToken).ConfigureAwait(false);
        }

        request.MarkCancelled("CANCELLED");

        await LeaveWorkflowOutcomeHelper.SaveWithConcurrencyTranslationAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);

        if (eventBus is not null)
        {
            var cancelledEvent = new LeaveRequestCancelledIntegrationEvent(
                Guid.CreateVersion7(),
                DateTime.UtcNow,
                tenantId,
                activeWorkflowInstanceId ?? request.RequestNo,
                LeaveModuleConstants.ModuleName,
                request.ReferenceId,
                request.RequestNo,
                request.EmployeeRefId,
                activeWorkflowInstanceId,
                command.Reason);

            await eventBus.PublishAsync(cancelledEvent, cancellationToken).ConfigureAwait(false);
        }

        if (approvalService is not null)
        {
            string documentKey = !string.IsNullOrWhiteSpace(request.RequestNo)
                ? request.RequestNo.Trim()
                : request.ReferenceId;

            await approvalService
                .CancelBySourceAsync(
                    LeaveModuleConstants.ModuleName,
                    LeaveModuleConstants.LeaveRequestDocumentTypeCode,
                    documentKey,
                    command.ActorId,
                    command.Reason,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, true, "Leave request cancelled.");
    }
}
