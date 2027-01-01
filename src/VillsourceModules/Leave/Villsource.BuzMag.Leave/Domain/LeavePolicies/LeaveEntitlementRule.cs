using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.LeavePolicies;

public sealed partial class LeaveEntitlementRule : BaseEntity<LeaveEntitlementRuleId>, IAuditableEntity, ISoftDeletable
{
    private LeaveEntitlementRule() { }

    public LeavePolicyId LeavePolicyId { get; private set; }
    public TenureMonths MinTenureMonths { get; private set; }
    public TenureMonths? MaxTenureMonths { get; private set; }
    public LeaveUnits EntitlementUnits { get; private set; } = LeaveUnits.Zero;

    public static LeaveEntitlementRule Create(
        LeavePolicyId leavePolicyId,
        TenureRange tenureRange,
        LeaveUnits entitlementUnits)
    {
        return new LeaveEntitlementRule
        {
            Id = LeaveEntitlementRuleId.NewV7(),
            LeavePolicyId = leavePolicyId,
            MinTenureMonths = tenureRange.MinMonths,
            MaxTenureMonths = tenureRange.MaxMonths,
            EntitlementUnits = entitlementUnits
        };
    }
}
