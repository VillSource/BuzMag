using Villsource.BuzMag.Leave.Domain.Identifiers;

namespace Villsource.BuzMag.Leave.Domain.Workflows;

public static class LeaveWorkflowBindingTierEvaluator
{
    public static LeaveWorkflowBinding? SelectBestMatch(
        IEnumerable<LeaveWorkflowBinding> activeBindings,
        LeaveTypeId leaveTypeId,
        BranchRefId? branchRefId)
    {
        ArgumentNullException.ThrowIfNull(activeBindings);

        return activeBindings
            .Select(binding => new
            {
                Binding = binding,
                Tier = GetSpecificityTier(binding, leaveTypeId, branchRefId)
            })
            .Where(x => x.Tier > 0)
            .OrderByDescending(x => x.Tier)
            .ThenByDescending(x => x.Binding.Priority)
            .ThenBy(x => x.Binding.Id.Value)
            .Select(x => x.Binding)
            .FirstOrDefault();
    }

    public static int GetSpecificityTier(
        LeaveWorkflowBinding binding,
        LeaveTypeId leaveTypeId,
        BranchRefId? branchRefId)
    {
        ArgumentNullException.ThrowIfNull(binding);

        bool leaveTypeMatches = binding.LeaveTypeId == leaveTypeId;
        bool branchMatches = branchRefId.HasValue && binding.BranchRefId == branchRefId;

        return (leaveTypeMatches, binding.LeaveTypeId.HasValue, branchMatches, binding.BranchRefId.HasValue) switch
        {
            (true, _, true, _) => 4,
            (true, _, false, false) => 3,
            (false, false, true, _) => 2,
            (false, false, false, false) => 1,
            _ => 0
        };
    }
}
