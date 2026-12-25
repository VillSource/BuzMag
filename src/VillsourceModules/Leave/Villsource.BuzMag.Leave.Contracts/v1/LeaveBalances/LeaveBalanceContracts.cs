using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;

public sealed record LeaveBalanceDto(
    string RefId,
    string EmployeeRefId,
    string LeaveTypeRefId,
    int PolicyYear,
    decimal Entitled,
    decimal CarriedOver,
    decimal Used,
    decimal Pending,
    decimal Expired,
    decimal Available,
    long Version);

public sealed record LeaveLedgerEntryDto(
    string RefId,
    string LeaveBalanceRefId,
    string TransactionType,
    decimal Amount,
    string? ReferenceEntityRefId,
    DateOnly? ExpiresAt,
    string? Remark,
    DateTimeOffset CreatedAt,
    string? CreatedBy);

public sealed record AccrueLeaveBalanceCommand(
    string EmployeeRefId,
    string LeaveTypeRefId,
    int PolicyYear,
    decimal Units,
    decimal CarryOverUnits = 0m,
    DateOnly? CarryOverExpiresAt = null,
    string? Remark = null) : ICommand<LeaveBalanceDto>;

public sealed record AdjustLeaveBalanceCommand(
    string EmployeeRefId,
    string LeaveTypeRefId,
    int PolicyYear,
    decimal DeltaUnits,
    string? Remark = null) : ICommand<LeaveBalanceDto>;

public sealed record GetLeaveBalancesByEmployeeAndYearQuery(
    string EmployeeRefId,
    int PolicyYear) : IQuery<IReadOnlyList<LeaveBalanceDto>>;

public sealed record GetLeaveLedgerEntriesQuery(
    string RefId,
    int PageNumber = 1,
    int PageSize = 50) : IQuery<PagedResponse<LeaveLedgerEntryDto>>;
