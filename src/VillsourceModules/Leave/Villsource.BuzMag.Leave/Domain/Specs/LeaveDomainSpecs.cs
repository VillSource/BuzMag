using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.Specs;

public sealed record CreateLeaveTypeSpec(
    LeaveCode Code,
    string Name,
    string? InternationalName,
    LeaveTypeCapabilities Capabilities);

public sealed record UpdateLeaveTypeSpec(
    string Name,
    string? InternationalName,
    LeaveTypeCapabilities Capabilities);

public sealed record CreateLeavePolicySpec(
    LeaveTypeId LeaveTypeId,
    LeaveCode Code,
    string Name,
    AccrualType AccrualType,
    CarryOverPolicy CarryOver,
    bool BlockOnUnscheduledDay = true);

public sealed record UpdateLeavePolicySpec(
    string Name,
    AccrualType AccrualType,
    CarryOverPolicy CarryOver,
    bool BlockOnUnscheduledDay);

public sealed record EntitlementRuleSpec(
    TenureRange TenureRange,
    LeaveUnits EntitlementUnits);

public sealed record LeaveRequestDraftSpec(
    LeaveRequestNo RequestNo,
    EmployeeRefId EmployeeRefId,
    LeaveTypeId LeaveTypeId,
    LeaveDateRange DateRange,
    LeaveDurationSpec Duration,
    string? Reason = null,
    IEnumerable<string>? AttachmentRefs = null);

public sealed record CalculatedLeaveDaySpec(
    DateOnly LeaveDate,
    LeaveDayPortion Portion,
    LeaveUnits DeductedUnits,
    string ResolvedDayType,
    ShiftDefinitionRefId? ShiftDefinitionRefId,
    bool WasCounted);
