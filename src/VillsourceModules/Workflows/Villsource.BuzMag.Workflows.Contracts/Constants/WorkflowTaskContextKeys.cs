namespace Villsource.BuzMag.Workflows.Contracts.Constants;

/// <summary>Optional task metadata in StartWorkflowRequest.Context. Supply trusted identity IDs.</summary>
public static class WorkflowTaskContextKeys
{
    public const string OwnerUserId = "ownerUserId";
    public const string InitiatorUserId = "initiatorUserId";
    public const string DocumentId = "documentId";
    public const string DocumentNumber = "documentNumber";
    public const string Title = "title";
}
