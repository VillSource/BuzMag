namespace Villsource.BuzMag.Elsa.Contracts.Services;

public sealed record DispatchWorkflowRequest(
    string WorkflowDefinitionId,
    string CorrelationId,
    IReadOnlyDictionary<string, object?> Input);

public sealed record DispatchWorkflowResult(
    bool Succeeded,
    string? WorkflowInstanceId,
    int? WorkflowVersion,
    string? ErrorMessage = null)
{
    public static DispatchWorkflowResult Success(string instanceId, int version) => new(true, instanceId, version, null);
    public static DispatchWorkflowResult Failure(string errorMessage) => new(false, null, null, errorMessage);
}

public interface IWorkflowDispatchGateway
{
    Task<DispatchWorkflowResult> DispatchLatestPublishedAsync(
        DispatchWorkflowRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelWorkflowInstanceAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default);
}
