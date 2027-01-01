using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Domain.Workflows;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

internal static class WorkflowBindingMapper
{
    public static LeaveWorkflowBindingDto ToDto(LeaveWorkflowBinding binding, string? leaveTypeRefId)
    {
        ArgumentNullException.ThrowIfNull(binding);

        return new LeaveWorkflowBindingDto(
            binding.ReferenceId.Value,
            binding.TriggerKey.Value,
            leaveTypeRefId,
            binding.BranchRefId?.Value,
            binding.WorkflowDefinitionId.Value,
            binding.IsActive,
            binding.Priority);
    }
}
