using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

internal static class LeavePolicyMapper
{
    internal static LeavePolicyDto ToDto(LeavePolicy entity, string leaveTypeRefId)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(leaveTypeRefId);

        return new LeavePolicyDto(
            entity.ReferenceId.Value,
            leaveTypeRefId,
            entity.Code.Value,
            entity.Name,
            entity.AccrualType.Key,
            entity.MaxCarryOverDays.Value,
            entity.CarryOverExpiryMonths,
            entity.BlockOnUnscheduledDay,
            entity.IsActive,
            entity.EntitlementRules
                .OrderBy(r => r.MinTenureMonths.Value)
                .Select(r => new LeaveEntitlementRuleDto(
                    r.MinTenureMonths.Value,
                    r.MaxTenureMonths?.Value,
                    r.EntitlementUnits.Value))
                .ToList());
    }
}
