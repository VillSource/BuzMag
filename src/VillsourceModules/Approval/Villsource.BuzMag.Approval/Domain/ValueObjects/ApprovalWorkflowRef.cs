namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

public sealed record ApprovalWorkflowRef
{
    private ApprovalWorkflowRef(string definitionId, string instanceId)
    {
        DefinitionId = definitionId;
        InstanceId = instanceId;
    }

    public string DefinitionId { get; }
    public string InstanceId { get; }

    public static ApprovalWorkflowRef Create(string definitionId, string instanceId) =>
        new(
            DomainText.Required(definitionId, ApprovalRules.MaxWorkflowIdLength),
            DomainText.Required(instanceId, ApprovalRules.MaxWorkflowIdLength));
}
