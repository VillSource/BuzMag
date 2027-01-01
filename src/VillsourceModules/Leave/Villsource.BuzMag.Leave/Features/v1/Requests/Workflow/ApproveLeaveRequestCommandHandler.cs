using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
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
    ILeaveBalanceTransactionCoordinator transactionCoordinator,
    ILeaveIntegrationEventPublisher eventPublisher)
    : ICommandHandler<ApproveLeaveRequestCommand, LeaveOutcomeResultDto>
{
    public async ValueTask<LeaveOutcomeResultDto> Handle(
        ApproveLeaveRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        WorkflowInstanceKey instanceKey = WorkflowInstanceKey.From(command.WorkflowInstanceId);
        return await transactionCoordinator.ExecuteForRequestAsync(
            command.LeaveRequestRefId,
            includeDays: false,
            (request, tenantId, ct) => ApproveCoreAsync(request, tenantId, instanceKey, command.ActorId, command.Remark, ct),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<LeaveOutcomeResultDto> ApproveCoreAsync(
        LeaveRequest request,
        string? tenantId,
        WorkflowInstanceKey instanceKey,
        string? actorId,
        string? remark,
        CancellationToken cancellationToken)
    {
        WorkflowCallbackDisposition disposition = request.EvaluateWorkflowCallback(instanceKey, LeaveRequestStatus.Approved);
        if (disposition != WorkflowCallbackDisposition.Apply)
        {
            string message = disposition == WorkflowCallbackDisposition.AlreadyInTargetState
                ? "Already approved."
                : "Ignored stale or invalid workflow callback.";
            return new LeaveOutcomeResultDto(request.ReferenceId.Value, request.Status.Key, false, message);
        }

        LeaveBalance balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == request.EmployeeRefId
                     && x.LeaveTypeId == request.LeaveTypeId
                     && x.PolicyYear == request.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave balance for request '{request.RequestNo.Value}' was not found.");

        LeaveLedgerEntry commitEntry = balance.Commit(request.TotalUnits, request.Id, request.RequestNo, remark, actorId);
        await dbContext.LeaveLedgerEntries.AddAsync(commitEntry, cancellationToken).ConfigureAwait(false);
        request.MarkApproved("APPROVED");

        await transactionCoordinator.SaveChangesWithConcurrencyGuardAsync(cancellationToken).ConfigureAwait(false);
        await eventPublisher.PublishApprovedAsync(request, tenantId, instanceKey, cancellationToken).ConfigureAwait(false);

        return new LeaveOutcomeResultDto(request.ReferenceId.Value, request.Status.Key, true, "Leave request approved.");
    }
}
