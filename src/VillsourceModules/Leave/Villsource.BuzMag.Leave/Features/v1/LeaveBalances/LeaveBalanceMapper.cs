using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveBalances;

internal static class LeaveBalanceMapper
{
    public static LeaveBalanceDto ToDto(LeaveBalance balance, string leaveTypeRefId)
    {
        ArgumentNullException.ThrowIfNull(balance);

        return new LeaveBalanceDto(
            balance.ReferenceId.Value,
            balance.EmployeeRefId.Value,
            leaveTypeRefId,
            balance.PolicyYear.Value,
            balance.Entitled.Value,
            balance.CarriedOver.Value,
            balance.Used.Value,
            balance.Pending.Value,
            balance.Expired.Value,
            balance.Available,
            balance.Version);
    }

    public static LeaveLedgerEntryDto ToLedgerEntryDto(
        LeaveLedgerEntry entry,
        string leaveBalanceRefId,
        Dictionary<LeaveRequestId, string> requestRefMap)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(requestRefMap);

        string? referenceEntityRefId = entry.ReferenceEntityId.HasValue
            && requestRefMap.TryGetValue(entry.ReferenceEntityId.Value, out string? refId)
            ? refId
            : null;

        return new LeaveLedgerEntryDto(
            entry.ReferenceId.Value,
            leaveBalanceRefId,
            entry.TransactionType.Key,
            entry.Amount.Value,
            referenceEntityRefId,
            entry.ExpiresAt,
            entry.Remark,
            entry.CreatedAt,
            entry.CreatedBy);
    }
}
