using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.Workflows;

public sealed partial class LeaveWorkflowBinding : AggregateRoot<LeaveWorkflowBindingId>, IAuditableEntity, ISoftDeletable
{
    private LeaveWorkflowBinding() { }

    public LeaveWorkflowBindingRefId ReferenceId { get; private set; }
    public WorkflowTriggerKey TriggerKey { get; private set; } = WorkflowTriggerKey.Default;
    public LeaveTypeId? LeaveTypeId { get; private set; }
    public BranchRefId? BranchRefId { get; private set; }
    public WorkflowDefinitionKey WorkflowDefinitionId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int Priority { get; private set; }

    public static LeaveWorkflowBinding Create(
        WorkflowDefinitionKey workflowDefinitionId,
        WorkflowTriggerKey? triggerKey = null,
        LeaveTypeId? leaveTypeId = null,
        BranchRefId? branchRefId = null,
        int priority = 0)
    {
        return new LeaveWorkflowBinding
        {
            Id = LeaveWorkflowBindingId.NewV7(),
            ReferenceId = LeaveWorkflowBindingRefId.Next(),
            TriggerKey = triggerKey ?? WorkflowTriggerKey.Default,
            LeaveTypeId = leaveTypeId,
            BranchRefId = branchRefId,
            WorkflowDefinitionId = workflowDefinitionId,
            IsActive = true,
            Priority = priority
        };
    }

    public void Update(
        WorkflowTriggerKey triggerKey,
        LeaveTypeId? leaveTypeId,
        BranchRefId? branchRefId,
        WorkflowDefinitionKey workflowDefinitionId,
        int priority)
    {
        TriggerKey = triggerKey;
        LeaveTypeId = leaveTypeId;
        BranchRefId = branchRefId;
        WorkflowDefinitionId = workflowDefinitionId;
        Priority = priority;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        IsActive = false;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }
}
