using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveBalances;

public sealed class AccrueLeaveBalanceCommandValidator : AbstractValidator<AccrueLeaveBalanceCommand>
{
    public AccrueLeaveBalanceCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(LeaveRules.MaxRefIdLength);
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.PolicyYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Units).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CarryOverUnits).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Remark).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class AccrueLeaveBalanceCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceLockProvider? balanceLockProvider = null)
    : ICommandHandler<AccrueLeaveBalanceCommand, LeaveBalanceDto>
{
    public async ValueTask<LeaveBalanceDto> Handle(AccrueLeaveBalanceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string employeeRefId = command.EmployeeRefId.Trim();
        string leaveTypeRefId = command.LeaveTypeRefId.Trim();

        Guid leaveTypeId = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.ReferenceId == leaveTypeRefId)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (leaveTypeId == Guid.Empty)
        {
            throw new NotFoundException($"Leave type '{leaveTypeRefId}' was not found.");
        }

        string? tenantId = dbContext.TenantInfo?.Id;
        using IDisposable? balanceLock = balanceLockProvider is null
            ? null
            : await balanceLockProvider
                .AcquireAsync(tenantId, employeeRefId, leaveTypeId, command.PolicyYear, cancellationToken)
                .ConfigureAwait(false);

        var balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == employeeRefId
                     && x.LeaveTypeId == leaveTypeId
                     && x.PolicyYear == command.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false);

        if (balance is null)
        {
            balance = LeaveBalance.Create(employeeRefId, leaveTypeId, command.PolicyYear);
            await dbContext.LeaveBalances.AddAsync(balance, cancellationToken).ConfigureAwait(false);
        }

        if (command.Units > 0m)
        {
            balance.Accrue(command.Units);
            await dbContext.LeaveLedgerEntries.AddAsync(
                LeaveLedgerEntry.Create(
                    balance.Id,
                    LeaveLedgerTransactionType.Accrual,
                    command.Units,
                    remark: command.Remark),
                cancellationToken).ConfigureAwait(false);
        }

        if (command.CarryOverUnits > 0m)
        {
            balance.CarryOver(command.CarryOverUnits);
            await dbContext.LeaveLedgerEntries.AddAsync(
                LeaveLedgerEntry.Create(
                    balance.Id,
                    LeaveLedgerTransactionType.CarryOver,
                    command.CarryOverUnits,
                    expiresAt: command.CarryOverExpiresAt,
                    remark: command.Remark),
                cancellationToken).ConfigureAwait(false);
        }

        await LeaveWorkflowOutcomeHelper.SaveWithConcurrencyTranslationAsync(dbContext, cancellationToken).ConfigureAwait(false);
        return ToDto(balance, employeeRefId, leaveTypeRefId);
    }

    private static LeaveBalanceDto ToDto(LeaveBalance b, string employeeRefId, string leaveTypeRefId) => new(
        b.ReferenceId, employeeRefId, leaveTypeRefId, b.PolicyYear,
        b.Entitled, b.CarriedOver, b.Used, b.Pending, b.Expired, b.Available, b.Version);
}

public sealed class AdjustLeaveBalanceCommandValidator : AbstractValidator<AdjustLeaveBalanceCommand>
{
    public AdjustLeaveBalanceCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(LeaveRules.MaxRefIdLength);
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.PolicyYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.DeltaUnits).NotEqual(0m);
        RuleFor(x => x.Remark).MaximumLength(LeaveRules.MaxRemarkLength);
    }
}

public sealed class AdjustLeaveBalanceCommandHandler(
    LeaveDbContext dbContext,
    ILeaveBalanceLockProvider? balanceLockProvider = null)
    : ICommandHandler<AdjustLeaveBalanceCommand, LeaveBalanceDto>
{
    public async ValueTask<LeaveBalanceDto> Handle(AdjustLeaveBalanceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string employeeRefId = command.EmployeeRefId.Trim();
        string leaveTypeRefId = command.LeaveTypeRefId.Trim();

        var leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == leaveTypeRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{leaveTypeRefId}' was not found.");

        string? tenantId = dbContext.TenantInfo?.Id;
        using IDisposable? balanceLock = balanceLockProvider is null
            ? null
            : await balanceLockProvider
                .AcquireAsync(tenantId, employeeRefId, leaveType.Id, command.PolicyYear, cancellationToken)
                .ConfigureAwait(false);

        var balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == employeeRefId
                     && x.LeaveTypeId == leaveType.Id
                     && x.PolicyYear == command.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false);

        if (balance is null)
        {
            balance = LeaveBalance.Create(employeeRefId, leaveType.Id, command.PolicyYear);
            await dbContext.LeaveBalances.AddAsync(balance, cancellationToken).ConfigureAwait(false);
        }

        balance.Adjust(command.DeltaUnits, leaveType.AllowNegativeBalance);

        await dbContext.LeaveLedgerEntries.AddAsync(
            LeaveLedgerEntry.Create(
                balance.Id,
                LeaveLedgerTransactionType.Adjust,
                command.DeltaUnits,
                remark: command.Remark),
            cancellationToken).ConfigureAwait(false);

        await LeaveWorkflowOutcomeHelper.SaveWithConcurrencyTranslationAsync(dbContext, cancellationToken).ConfigureAwait(false);

        return new LeaveBalanceDto(
            balance.ReferenceId, employeeRefId, leaveType.ReferenceId, balance.PolicyYear,
            balance.Entitled, balance.CarriedOver, balance.Used, balance.Pending, balance.Expired, balance.Available, balance.Version);
    }
}

public sealed class GetLeaveBalancesByEmployeeAndYearQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveBalancesByEmployeeAndYearQuery, IReadOnlyList<LeaveBalanceDto>>
{
    public async ValueTask<IReadOnlyList<LeaveBalanceDto>> Handle(
        GetLeaveBalancesByEmployeeAndYearQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string employeeRefId = query.EmployeeRefId.Trim();

        var items = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == employeeRefId && x.PolicyYear == query.PolicyYear)
            .OrderBy(x => x.LeaveTypeId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var typeIds = items.Select(x => x.LeaveTypeId).Distinct().ToList();
        var typeRefMap = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => typeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.ReferenceId, cancellationToken)
            .ConfigureAwait(false);

        return items.Select(b => new LeaveBalanceDto(
            b.ReferenceId,
            b.EmployeeRefId,
            typeRefMap.GetValueOrDefault(b.LeaveTypeId, string.Empty),
            b.PolicyYear,
            b.Entitled,
            b.CarriedOver,
            b.Used,
            b.Pending,
            b.Expired,
            b.Available,
            b.Version)).ToList();
    }
}

public sealed class GetLeaveLedgerEntriesQueryValidator : AbstractValidator<GetLeaveLedgerEntriesQuery>
{
    public GetLeaveLedgerEntriesQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetLeaveLedgerEntriesQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveLedgerEntriesQuery, PagedResponse<LeaveLedgerEntryDto>>
{
    public async ValueTask<PagedResponse<LeaveLedgerEntryDto>> Handle(
        GetLeaveLedgerEntriesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string leaveBalanceRefId = query.RefId.Trim();
        Guid leaveBalanceId = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(x => x.ReferenceId == leaveBalanceRefId)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (leaveBalanceId == Guid.Empty)
        {
            throw new NotFoundException($"Leave balance '{leaveBalanceRefId}' was not found.");
        }

        var page = await PagedResponseHelper.CreateAsync(
            dbContext.LeaveLedgerEntries
                .AsNoTracking()
                .Where(x => x.LeaveBalanceId == leaveBalanceId)
                .OrderByDescending(x => x.CreatedAt),
            query.PageNumber,
            query.PageSize,
            cancellationToken).ConfigureAwait(false);

        var refEntityIds = page.Items
            .Where(x => x.ReferenceEntityId.HasValue)
            .Select(x => x.ReferenceEntityId!.Value)
            .Distinct()
            .ToList();

        var requestRefMap = refEntityIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => refEntityIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

        return new PagedResponse<LeaveLedgerEntryDto>
        {
            Items = page.Items.Select(x => new LeaveLedgerEntryDto(
                x.ReferenceId,
                leaveBalanceRefId,
                x.TransactionType.Key,
                x.Amount,
                x.ReferenceEntityId.HasValue && requestRefMap.TryGetValue(x.ReferenceEntityId.Value, out string? refId)
                    ? refId
                    : null,
                x.ExpiresAt,
                x.Remark,
                x.CreatedAt,
                x.CreatedBy)).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }
}
