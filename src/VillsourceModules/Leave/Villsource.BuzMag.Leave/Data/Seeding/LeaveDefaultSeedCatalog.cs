using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Data.Seeding;

internal static class LeaveDefaultSeedCatalog
{
    public static readonly LeaveCode AnnualCode = LeaveCode.From("ANNUAL");
    public static readonly LeaveCode AnnualStandardPolicyCode = LeaveCode.From("ANNUAL-STD");

    public static IReadOnlyList<CreateLeaveTypeSpec> DefaultLeaveTypes { get; } =
    [
        new(
            Code: AnnualCode,
            Name: "Annual Leave",
            InternationalName: "Annual Leave",
            Capabilities: new LeaveTypeCapabilities(
                IsPaid: true,
                AllowFullDay: true,
                AllowHalfDay: true)),
        new(
            Code: LeaveCode.From("SICK"),
            Name: "Sick Leave",
            InternationalName: "Sick Leave",
            Capabilities: new LeaveTypeCapabilities(
                IsPaid: true,
                AllowFullDay: true,
                AllowHalfDay: true)),
        new(
            Code: LeaveCode.From("COMP_OFF"),
            Name: "Compensatory Off",
            InternationalName: "Compensatory Off",
            Capabilities: new LeaveTypeCapabilities(
                IsPaid: true,
                AllowFullDay: true,
                AllowHalfDay: true,
                IsCompOff: true))
    ];

    public static CreateLeavePolicySpec BuildAnnualStandardPolicySpec(LeaveTypeId annualLeaveTypeId) =>
        new(
            LeaveTypeId: annualLeaveTypeId,
            Code: AnnualStandardPolicyCode,
            Name: "Standard Annual Leave Policy",
            AccrualType: AccrualType.UpfrontYearly,
            CarryOver: CarryOverPolicy.Create(maxCarryOverDays: 5m, carryOverExpiryMonths: 3),
            BlockOnUnscheduledDay: true);

    public static IReadOnlyList<EntitlementRuleSpec> AnnualStandardEntitlementRules { get; } =
    [
        new(TenureRange.Create(0, 11), LeaveUnits.From(6m)),
        new(TenureRange.Create(12, 35), LeaveUnits.From(10m)),
        new(TenureRange.Create(36, null), LeaveUnits.From(15m))
    ];
}
