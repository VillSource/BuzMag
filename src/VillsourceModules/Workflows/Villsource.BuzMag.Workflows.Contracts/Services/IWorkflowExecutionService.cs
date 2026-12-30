namespace Villsource.BuzMag.Workflows.Contracts.Services;

/// <summary>
/// Identifies the workflow author using Person reference IDs: the anchor (subject person/owner
/// whose org context drives resolution) and the optional initiator (the person who triggered the workflow).
/// </summary>
public sealed record WorkflowAuthor(
    string Anchor,
    string? Initiator = null);

/// <summary>
/// Request to start a published workflow instance for a domain object.
/// </summary>
public sealed record StartWorkflowRequest(
    string WorkflowId,
    string CorrelationId,
    string ObjectType,
    string SourceName,
    WorkflowAuthor Author,
    IReadOnlyDictionary<string, object?>? Context = null);

/// <summary>
/// Outcome of starting a workflow instance.
/// </summary>
public sealed record StartWorkflowResult(
    bool Succeeded,
    string? WorkflowInstanceId,
    string? WorkflowDefinitionId,
    int? WorkflowVersion,
    string? CorrelationId,
    string? ErrorMessage = null)
{
    public static StartWorkflowResult Success(
        string workflowInstanceId,
        string workflowDefinitionId,
        int workflowVersion,
        string correlationId) =>
        new(true, workflowInstanceId, workflowDefinitionId, workflowVersion, correlationId, null);

    public static StartWorkflowResult Failure(string errorMessage) =>
        new(false, null, null, null, null, errorMessage);
}

/// <summary>
/// Internal service for launching Elsa workflow instances from other modules.
/// Not exposed as a public HTTP endpoint.
/// </summary>
public interface IWorkflowExecutionService: IWorkflowExecutionRunner, IWorkflowExecutionStopper
{
}
