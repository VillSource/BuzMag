using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.Events;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

public sealed class ApproveLeaveRequestCommandValidator : AbstractValidator<ApproveLeaveRequestCommand>
{
    public ApproveLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestRefId).NotEmpty();
        RuleFor(x => x.WorkflowInstanceId).NotEmpty().MaximumLength(LeaveRules.MaxWorkflowInstanceIdLength);
        RuleFor(x => x.ActorId).MaximumLength(LeaveRules.MaxActorIdLength);
        RuleFor(x => x.Remark).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class ApproveLeaveRequestCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceLockProvider balanceLockProvider,
    IEventBus? eventBus = null)
    : ICommandHandler<ApproveLeaveRequestCommand, LeaveOutcomeResultDto>
{
    public async ValueTask<LeaveOutcomeResultDto> Handle(
        ApproveLeaveRequestCommand command,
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

        if (request.Status == LeaveRequestStatus.Approved
            && string.Equals(request.CurrentWorkflowInstanceId, command.WorkflowInstanceId, StringComparison.Ordinal))
        {
            return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, false, "Already approved.");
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

        balance.Commit(request.TotalUnits);

        var commitEntry = LeaveLedgerEntry.Create(
            balance.Id,
            LeaveLedgerTransactionType.Commit,
            request.TotalUnits,
            referenceEntityId: request.Id,
            remark: command.Remark ?? $"Committed on approval of leave request {request.RequestNo}.",
            createdBy: command.ActorId);

        await dbContext.LeaveLedgerEntries.AddAsync(commitEntry, cancellationToken).ConfigureAwait(false);
        request.MarkApproved("APPROVED");

        await LeaveWorkflowOutcomeHelper.SaveWithConcurrencyTranslationAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);

        if (eventBus is not null)
        {
            var leaveTypeInfo = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.Id == request.LeaveTypeId)
                .Select(x => new { x.ReferenceId, x.Code })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            var approvedEvent = new LeaveRequestApprovedIntegrationEvent(
                Guid.CreateVersion7(),
                DateTime.UtcNow,
                tenantId,
                command.WorkflowInstanceId,
                LeaveModuleConstants.ModuleName,
                request.ReferenceId,
                request.RequestNo,
                request.EmployeeRefId,
                leaveTypeInfo?.ReferenceId ?? string.Empty,
                leaveTypeInfo?.Code ?? string.Empty,
                request.StartDate,
                request.EndDate,
                request.TotalUnits,
                request.UnitType.Key,
                command.WorkflowInstanceId);

            await eventBus.PublishAsync(approvedEvent, cancellationToken).ConfigureAwait(false);
        }

        return new LeaveOutcomeResultDto(request.ReferenceId, request.Status.Key, true, "Leave request approved.");
    }
}
