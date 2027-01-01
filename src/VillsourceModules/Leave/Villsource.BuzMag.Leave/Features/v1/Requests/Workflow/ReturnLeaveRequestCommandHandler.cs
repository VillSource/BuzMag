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
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

public sealed class ReturnLeaveRequestCommandValidator : AbstractValidator<ReturnLeaveRequestCommand>
{
    public ReturnLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestRefId).NotEmpty();
        RuleFor(x => x.WorkflowInstanceId).NotEmpty().MaximumLength(LeaveRules.MaxWorkflowInstanceIdLength);
        RuleFor(x => x.ActorId).MaximumLength(LeaveRules.MaxActorIdLength);
        RuleFor(x => x.Reason).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class ReturnLeaveRequestCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceTransactionCoordinator transactionCoordinator)
    : ICommandHandler<ReturnLeaveRequestCommand, LeaveOutcomeResultDto>
{
    public async ValueTask<LeaveOutcomeResultDto> Handle(
        ReturnLeaveRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        WorkflowInstanceKey instanceKey = WorkflowInstanceKey.From(command.WorkflowInstanceId);
        return await transactionCoordinator.ExecuteForRequestAsync(
            command.LeaveRequestRefId,
            includeDays: false,
            (request, _, ct) => ReturnCoreAsync(request, instanceKey, command.ActorId, command.Reason, ct),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<LeaveOutcomeResultDto> ReturnCoreAsync(
        LeaveRequest request,
        WorkflowInstanceKey instanceKey,
        string? actorId,
        string? reason,
        CancellationToken cancellationToken)
    {
        WorkflowCallbackDisposition disposition = request.EvaluateWorkflowCallback(instanceKey, LeaveRequestStatus.Returned);
        if (disposition != WorkflowCallbackDisposition.Apply)
        {
            string message = disposition == WorkflowCallbackDisposition.AlreadyInTargetState
                ? "Already returned."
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

        LeaveLedgerEntry releaseEntry = balance.Release(
            request.TotalUnits,
            request.Id,
            $"Released on return of leave request {request.RequestNo.Value}.",
            reason,
            actorId);

        await dbContext.LeaveLedgerEntries.AddAsync(releaseEntry, cancellationToken).ConfigureAwait(false);
        request.MarkReturned("RETURNED");

        await transactionCoordinator.SaveChangesWithConcurrencyGuardAsync(cancellationToken).ConfigureAwait(false);
        return new LeaveOutcomeResultDto(request.ReferenceId.Value, request.Status.Key, true, "Leave request returned for revision.");
    }
}
