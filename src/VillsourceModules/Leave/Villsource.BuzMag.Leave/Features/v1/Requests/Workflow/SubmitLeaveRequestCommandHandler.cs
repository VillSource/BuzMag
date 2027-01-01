using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Services;
using Villsource.BuzMag.Leave.Services.Workflows;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

public sealed class SubmitLeaveRequestCommandValidator : AbstractValidator<SubmitLeaveRequestCommand>
{
    public SubmitLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestRefId).NotEmpty();
        RuleFor(x => x.ActorId).MaximumLength(LeaveRules.MaxActorIdLength);
    }
}

public sealed class SubmitLeaveRequestCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceTransactionCoordinator transactionCoordinator,
    ILeaveCalculationService calculationService,
    ILeaveWorkflowBindingResolver bindingResolver,
    ILeaveActorResolver actorResolver,
    ILeaveWorkflowDispatcher workflowDispatcher)
    : ICommandHandler<SubmitLeaveRequestCommand, LeaveSubmissionResultDto>
{
    public async ValueTask<LeaveSubmissionResultDto> Handle(
        SubmitLeaveRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await transactionCoordinator.ExecuteForRequestAsync(
            command.LeaveRequestRefId,
            includeDays: true,
            (request, tenantId, ct) => SubmitCoreAsync(request, tenantId ?? "default", command.ActorId, ct),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<LeaveSubmissionResultDto> SubmitCoreAsync(
        LeaveRequest request,
        string tenantId,
        string? actorId,
        CancellationToken cancellationToken)
    {
        LeaveType leaveType = await LoadAndValidateSubmittableAsync(request, cancellationToken)
            .ConfigureAwait(false);

        LeaveEmployeeWorkflowContext employeeContext = await actorResolver
            .ResolveEmployeeContextAsync(request.EmployeeRefId, cancellationToken)
            .ConfigureAwait(false);

        var binding = await bindingResolver
            .ResolveForSubmissionAsync(request.LeaveTypeId, employeeContext.BranchRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new CustomException(
                "No active workflow binding is configured for leave submission.",
                [],
                HttpStatusCode.UnprocessableEntity);

        LeaveCalculationResultDto calc = await CalculateAndValidateScheduleAsync(request, cancellationToken)
            .ConfigureAwait(false);

        DateTimeOffset submittedAt = DateTimeOffset.UtcNow;
        ReservationState reservation = await ReserveBalanceAsync(request, leaveType, calc, actorId, submittedAt, cancellationToken)
            .ConfigureAwait(false);

        int attemptNumber = await GetNextAttemptNumberAsync(request.Id, cancellationToken).ConfigureAwait(false);
        LeaveRequestPriorState priorRequestState = request.CapturePriorState();

        LeaveWorkflowDispatchOutcome outcome = await workflowDispatcher.DispatchAsync(
            new LeaveWorkflowDispatchContext(
                request,
                leaveType,
                binding.WorkflowDefinitionId,
                tenantId,
                attemptNumber,
                employeeContext,
                calc,
                actorId,
                submittedAt),
            cancellationToken).ConfigureAwait(false);

        if (!outcome.Succeeded || !outcome.WorkflowInstanceId.HasValue)
        {
            await CompensateFailedDispatchAsync(request, priorRequestState, reservation, outcome, cancellationToken)
                .ConfigureAwait(false);
            throw new CustomException(
                $"Workflow dispatch failed: {outcome.ErrorMessage ?? "Unknown error."}",
                [],
                HttpStatusCode.BadGateway);
        }

        await PersistSubmittedStateAsync(request, calc, outcome, submittedAt, actorId, cancellationToken)
            .ConfigureAwait(false);

        return new LeaveSubmissionResultDto(
            request.ReferenceId.Value,
            request.RequestNo.Value,
            attemptNumber,
            binding.WorkflowDefinitionId.Value,
            1,
            outcome.WorkflowInstanceId.Value.Value,
            outcome.CorrelationId,
            calc.TotalUnits,
            reservation.Balance.Available);
    }

    private async Task<LeaveType> LoadAndValidateSubmittableAsync(
        LeaveRequest request,
        CancellationToken cancellationToken)
    {
        LeaveType leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.LeaveTypeId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{request.LeaveTypeId.Value}' was not found.");

        request.EnsureSubmittable(leaveType);
        return leaveType;
    }

    private async Task<LeaveCalculationResultDto> CalculateAndValidateScheduleAsync(
        LeaveRequest request,
        CancellationToken cancellationToken)
    {
        LeaveCalculationResultDto calc = await calculationService.CalculateAsync(
            request.EmployeeRefId.Value,
            request.LeaveTypeId.Value,
            request.StartDate,
            request.EndDate,
            request.Portion,
            request.RequestedHoursPerDay?.Value,
            excludeLeaveRequestId: request.Id.Value,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (calc.HasOverlap)
        {
            throw new CustomException(string.Join(" ", calc.ValidationErrors), [], HttpStatusCode.Conflict);
        }

        var nonBalanceErrors = calc.ValidationErrors
            .Where(e => !e.StartsWith(LeaveCalculationService.InsufficientBalancePrefix, StringComparison.Ordinal))
            .ToList();

        if (nonBalanceErrors.Count > 0)
        {
            throw new CustomException(string.Join(" ", nonBalanceErrors), [], HttpStatusCode.UnprocessableEntity);
        }

        return calc;
    }

    private async Task<ReservationState> ReserveBalanceAsync(
        LeaveRequest request,
        LeaveType leaveType,
        LeaveCalculationResultDto calc,
        string? actorId,
        DateTimeOffset submittedAt,
        CancellationToken cancellationToken)
    {
        LeaveBalance? balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == request.EmployeeRefId
                     && x.LeaveTypeId == request.LeaveTypeId
                     && x.PolicyYear == request.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false);

        bool createdNew = false;
        if (balance is null)
        {
            if (!leaveType.AllowNegativeBalance)
            {
                throw new CustomException(
                    "Insufficient leave balance. No leave balance record exists for this leave type and policy year.",
                    [],
                    HttpStatusCode.Conflict);
            }

            balance = LeaveBalance.Create(request.EmployeeRefId, request.LeaveTypeId, request.PolicyYear);
            await dbContext.LeaveBalances.AddAsync(balance, cancellationToken).ConfigureAwait(false);
            createdNew = true;
        }

        LeaveBalanceSnapshot snapshot = balance.CaptureSnapshot();
        LeaveLedgerEntry entry = ExecuteReserve(balance, calc.TotalUnits, leaveType.AllowNegativeBalance, request, actorId, submittedAt);
        await dbContext.LeaveLedgerEntries.AddAsync(entry, cancellationToken).ConfigureAwait(false);

        return new ReservationState(balance, createdNew, snapshot, entry);
    }

    private static LeaveLedgerEntry ExecuteReserve(
        LeaveBalance balance,
        decimal totalUnits,
        bool allowNegative,
        LeaveRequest request,
        string? actorId,
        DateTimeOffset submittedAt)
    {
        try
        {
            return balance.Reserve(
                LeaveUnits.From(totalUnits),
                allowNegative,
                request.Id,
                request.RequestNo,
                actorId,
                submittedAt);
        }
        catch (CustomException ex)
        {
            throw new CustomException(ex.Message, [], HttpStatusCode.Conflict);
        }
        catch (InvalidOperationException ex)
        {
            throw new CustomException(ex.Message, [], HttpStatusCode.Conflict);
        }
    }

    private async Task<int> GetNextAttemptNumberAsync(LeaveRequestId requestId, CancellationToken cancellationToken)
    {
        int maxAttempt = await dbContext.LeaveWorkflowExecutions
            .Where(x => x.LeaveRequestId == requestId)
            .MaxAsync(x => (int?)x.AttemptNumber, cancellationToken)
            .ConfigureAwait(false) ?? 0;

        return maxAttempt + 1;
    }

    private async Task CompensateFailedDispatchAsync(
        LeaveRequest request,
        LeaveRequestPriorState priorRequestState,
        ReservationState reservation,
        LeaveWorkflowDispatchOutcome outcome,
        CancellationToken cancellationToken)
    {
        if (reservation.CreatedNewBalance)
        {
            dbContext.LeaveBalances.Remove(reservation.Balance);
        }
        else
        {
            reservation.Balance.RestoreSnapshot(reservation.PriorSnapshot);
            dbContext.Entry(reservation.Balance).State = EntityState.Unchanged;
        }

        dbContext.LeaveLedgerEntries.Remove(reservation.ReserveEntry);
        request.RestoreToPriorState(priorRequestState);
        dbContext.Entry(request).State = EntityState.Unchanged;

        outcome.Execution.MarkFailed(outcome.ErrorMessage ?? "Workflow dispatch failed.");
        await dbContext.LeaveWorkflowExecutions.AddAsync(outcome.Execution, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task PersistSubmittedStateAsync(
        LeaveRequest request,
        LeaveCalculationResultDto calc,
        LeaveWorkflowDispatchOutcome outcome,
        DateTimeOffset submittedAt,
        string? actorId,
        CancellationToken cancellationToken)
    {
        await dbContext.LeaveWorkflowExecutions.AddAsync(outcome.Execution, cancellationToken).ConfigureAwait(false);

        var daySpecs = calc.Days
            .Select(d => new CalculatedLeaveDaySpec(
                d.Date,
                LeaveDayPortion.FromKey(d.Portion),
                LeaveUnits.From(d.DeductedUnits),
                d.ResolvedDayType,
                string.IsNullOrWhiteSpace(d.ShiftDefinitionRefId) ? null : ShiftDefinitionRefId.From(d.ShiftDefinitionRefId),
                d.WasCounted))
            .ToList();

        LeaveDaysReconciliationResult diff = request.ApplyCalculatedSchedule(daySpecs, LeaveUnits.From(calc.TotalUnits));
        if (diff.RemovedDays.Count > 0)
        {
            dbContext.LeaveRequestDays.RemoveRange(diff.RemovedDays);
        }

        if (diff.AddedDays.Count > 0)
        {
            dbContext.LeaveRequestDays.AddRange(diff.AddedDays);
        }

        request.MarkSubmitted(submittedAt, outcome.WorkflowInstanceId!.Value);

        try
        {
            await transactionCoordinator.SaveChangesWithConcurrencyGuardAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            await workflowDispatcher.TryCancelOrphanedApprovalAsync(request.DocumentKey, actorId, "Persistence rollback")
                .ConfigureAwait(false);
            throw;
        }
    }

    private sealed record ReservationState(
        LeaveBalance Balance,
        bool CreatedNewBalance,
        LeaveBalanceSnapshot PriorSnapshot,
        LeaveLedgerEntry ReserveEntry);
}
