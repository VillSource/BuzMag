using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.Workflows;

public sealed partial class LeaveWorkflowBinding : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private LeaveWorkflowBinding() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string TriggerKey { get; private set; } = LeaveRules.DefaultTriggerKey;
    public Guid? LeaveTypeId { get; private set; }
    public string? BranchRefId { get; private set; }
    public string WorkflowDefinitionId { get; private set; } = default!;
    public bool IsActive { get; private set; } = true;
    public int Priority { get; private set; }

    public static LeaveWorkflowBinding Create(
        string workflowDefinitionId,
        string? triggerKey = null,
        Guid? leaveTypeId = null,
        string? branchRefId = null,
        int priority = 0)
    {
        return new LeaveWorkflowBinding
        {
            Id = Guid.CreateVersion7(),
            TriggerKey = LeaveRules.NormalizeRequiredText(
                string.IsNullOrWhiteSpace(triggerKey) ? LeaveRules.DefaultTriggerKey : triggerKey,
                nameof(triggerKey),
                LeaveRules.MaxTriggerKeyLength),
            LeaveTypeId = leaveTypeId,
            BranchRefId = LeaveRules.NormalizeOptionalText(branchRefId, LeaveRules.MaxRefIdLength, nameof(branchRefId)),
            WorkflowDefinitionId = LeaveRules.NormalizeRequiredText(
                workflowDefinitionId,
                nameof(workflowDefinitionId),
                LeaveRules.MaxWorkflowDefinitionIdLength),
            IsActive = true,
            Priority = priority
        };
    }

    public void Update(
        string triggerKey,
        Guid? leaveTypeId,
        string? branchRefId,
        string workflowDefinitionId,
        int priority)
    {
        TriggerKey = LeaveRules.NormalizeRequiredText(triggerKey, nameof(triggerKey), LeaveRules.MaxTriggerKeyLength);
        LeaveTypeId = leaveTypeId;
        BranchRefId = LeaveRules.NormalizeOptionalText(branchRefId, LeaveRules.MaxRefIdLength, nameof(branchRefId));
        WorkflowDefinitionId = LeaveRules.NormalizeRequiredText(workflowDefinitionId, nameof(workflowDefinitionId), LeaveRules.MaxWorkflowDefinitionIdLength);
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
