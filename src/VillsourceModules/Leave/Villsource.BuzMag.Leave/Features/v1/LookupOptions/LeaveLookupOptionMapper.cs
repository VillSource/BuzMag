using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Features.v1.LookupOptions;

internal sealed record LeaveTypeLookupRow(
    LeaveTypeRefId ReferenceId,
    LeaveCode Code,
    string Name,
    string? InternationalName,
    bool IsPaid,
    bool AllowFullDay,
    bool AllowHalfDay,
    bool AllowHour,
    bool RequiresAttachment,
    bool IsCompOff,
    bool IsActive);

internal sealed record LeavePolicyLookupRow(
    LeavePolicyRefId ReferenceId,
    LeaveCode Code,
    string Name,
    LeaveTypeId LeaveTypeId,
    AccrualType AccrualType,
    bool IsActive);

internal static class LeaveLookupOptionMapper
{
    public static UnifiedOptionItemDto ToOptionItem(LeaveTypeLookupRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new UnifiedOptionItemDto(
            row.ReferenceId.Value,
            $"{row.Code.Value} - {row.Name}",
            row.InternationalName,
            !row.IsActive,
            new Dictionary<string, object>
            {
                ["refId"] = row.ReferenceId.Value,
                ["code"] = row.Code.Value,
                ["internationalName"] = row.InternationalName ?? string.Empty,
                ["isPaid"] = row.IsPaid,
                ["allowFullDay"] = row.AllowFullDay,
                ["allowHalfDay"] = row.AllowHalfDay,
                ["allowHour"] = row.AllowHour,
                ["requiresAttachment"] = row.RequiresAttachment,
                ["isCompOff"] = row.IsCompOff,
                ["isActive"] = row.IsActive
            });
    }

    public static UnifiedOptionItemDto ToOptionItem(LeavePolicyLookupRow row, string leaveTypeRefId)
    {
        ArgumentNullException.ThrowIfNull(row);

        string accrualTypeKey = row.AccrualType.Key;
        return new UnifiedOptionItemDto(
            row.ReferenceId.Value,
            $"{row.Code.Value} - {row.Name}",
            accrualTypeKey,
            !row.IsActive,
            new Dictionary<string, object>
            {
                ["refId"] = row.ReferenceId.Value,
                ["code"] = row.Code.Value,
                ["leaveTypeRefId"] = leaveTypeRefId,
                ["accrualType"] = accrualTypeKey,
                ["isActive"] = row.IsActive
            });
    }
}
