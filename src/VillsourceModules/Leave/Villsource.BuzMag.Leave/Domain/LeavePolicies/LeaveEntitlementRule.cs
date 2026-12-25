using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Leave.Domain.LeavePolicies;

public sealed partial class LeaveEntitlementRule : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private LeaveEntitlementRule() { }

    public Guid LeavePolicyId { get; private set; }
    public int MinTenureMonths { get; private set; }
    public int? MaxTenureMonths { get; private set; }
    public decimal EntitlementUnits { get; private set; }

    public static LeaveEntitlementRule Create(
        Guid leavePolicyId,
        int minTenureMonths,
        int? maxTenureMonths,
        decimal entitlementUnits)
    {
        if (leavePolicyId == Guid.Empty)
        {
            throw new ArgumentException("LeavePolicyId is required.", nameof(leavePolicyId));
        }

        if (minTenureMonths < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minTenureMonths), "MinTenureMonths cannot be negative.");
        }

        if (maxTenureMonths is not null && maxTenureMonths < minTenureMonths)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTenureMonths), "MaxTenureMonths cannot be less than MinTenureMonths.");
        }

        if (entitlementUnits < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(entitlementUnits), "EntitlementUnits cannot be negative.");
        }

        return new LeaveEntitlementRule
        {
            Id = Guid.CreateVersion7(),
            LeavePolicyId = leavePolicyId,
            MinTenureMonths = minTenureMonths,
            MaxTenureMonths = maxTenureMonths,
            EntitlementUnits = entitlementUnits
        };
    }
}
