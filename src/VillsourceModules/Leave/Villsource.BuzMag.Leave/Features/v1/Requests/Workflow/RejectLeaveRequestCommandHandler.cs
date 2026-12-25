using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

public sealed class RejectLeaveRequestCommandValidator : AbstractValidator<RejectLeaveRequestCommand>
{
    public RejectLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestRefId).NotEmpty();
        RuleFor(x => x.WorkflowInstanceId).NotEmpty().MaximumLength(LeaveRules.MaxWorkflowInstanceIdLength);
        RuleFor(x => x.ActorId).MaximumLength(LeaveRules.MaxActorIdLength);
        RuleFor(x => x.Reason).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class RejectLeaveRequestCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceLockProvider balanceLockProvider)
    : ICommandHandler<RejectLeaveRequestCommand, LeaveOutcomeResultDto>
{
    public async ValueTask<LeaveOutcomeResultDto> Handle(
        RejectLeaveRequestCommand command,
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

        if (request.Status == LeaveRequestStatus.Rejected
            && string.Equals(request.CurrentWorkflowInstanceId, command.WorkflowInstanceId, StringComparison.Ordinal))
        {
            return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, false, "Already rejected.");
        }

        if (request.Status != LeaveRequestStatus.Submitted
            || !string.Equals(request.CurrentWorkflowInstanceId, command.WorkflowInstanceId, StringComparison.Ordinal))
        {
            return new LeaveOutcomeResultDto(
                request.ReferenceId,
                request.Status.Key,
                false,
                "Ignored stale or invalid workflow callback.");
        }

        var balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == request.EmployeeRefId
                     && x.LeaveTypeId == request.LeaveTypeId
                     && x.PolicyYear == request.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave balance for request '{request.RequestNo}' was not found.");

        balance.Release(request.TotalUnits);

        var releaseEntry = LeaveLedgerEntry.Create(
            balance.Id,
            LeaveLedgerTransactionType.Release,
            request.TotalUnits,
            referenceEntityId: request.Id,
            remark: command.Reason ?? $"Released on rejection of leave request {request.RequestNo}.",
            createdBy: command.ActorId);

        await dbContext.LeaveLedgerEntries.AddAsync(releaseEntry, cancellationToken).ConfigureAwait(false);
        request.MarkRejected("REJECTED");

        await LeaveWorkflowOutcomeHelper.SaveWithConcurrencyTranslationAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);

        return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, true, "Leave request rejected.");
    }
}
