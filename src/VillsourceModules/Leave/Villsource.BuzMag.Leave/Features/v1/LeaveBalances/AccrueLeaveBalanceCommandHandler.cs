using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Features.v1.Shared;
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveBalances;

public sealed class AccrueLeaveBalanceCommandValidator : AbstractValidator<AccrueLeaveBalanceCommand>
{
    public AccrueLeaveBalanceCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(LeaveRules.MaxRefIdLength);
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.PolicyYear).InclusiveBetween(PolicyYear.MinYear, PolicyYear.MaxYear);
        RuleFor(x => x.Units).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CarryOverUnits).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Remark).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class AccrueLeaveBalanceCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceTransactionCoordinator transactionCoordinator)
    : ICommandHandler<AccrueLeaveBalanceCommand, LeaveBalanceDto>
{
    public async ValueTask<LeaveBalanceDto> Handle(
        AccrueLeaveBalanceCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        EmployeeRefId employeeRefId = EmployeeRefId.From(command.EmployeeRefId);
        PolicyYear policyYear = PolicyYear.From(command.PolicyYear);
        LeaveType leaveType = await LeaveReferenceLookup
            .RequireLeaveTypeAsync(dbContext, command.LeaveTypeRefId, cancellationToken)
            .ConfigureAwait(false);

        using IDisposable balanceLock = await transactionCoordinator
            .AcquireBalanceLockAsync(employeeRefId, leaveType.Id, policyYear, cancellationToken)
            .ConfigureAwait(false);

        LeaveBalance? balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == employeeRefId
                     && x.LeaveTypeId == leaveType.Id
                     && x.PolicyYear == policyYear,
                cancellationToken)
            .ConfigureAwait(false);

        if (balance is null)
        {
            balance = LeaveBalance.Create(employeeRefId, leaveType.Id, policyYear);
            await dbContext.LeaveBalances.AddAsync(balance, cancellationToken).ConfigureAwait(false);
        }

        LeaveUnits accrueUnits = LeaveUnits.From(command.Units);
        if (accrueUnits.IsPositive)
        {
            LeaveLedgerEntry accrualEntry = balance.Accrue(accrueUnits, command.Remark);
            await dbContext.LeaveLedgerEntries.AddAsync(accrualEntry, cancellationToken).ConfigureAwait(false);
        }

        LeaveUnits carryOverUnits = LeaveUnits.From(command.CarryOverUnits);
        if (carryOverUnits.IsPositive)
        {
            LeaveLedgerEntry carryOverEntry = balance.CarryOver(
                carryOverUnits,
                command.CarryOverExpiresAt,
                command.Remark);
            await dbContext.LeaveLedgerEntries.AddAsync(carryOverEntry, cancellationToken).ConfigureAwait(false);
        }

        await transactionCoordinator.SaveChangesWithConcurrencyGuardAsync(cancellationToken).ConfigureAwait(false);
        return LeaveBalanceMapper.ToDto(balance, leaveType.ReferenceId.Value);
    }
}
