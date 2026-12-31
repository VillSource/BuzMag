namespace Villsource.BuzMag.Elsa.Contracts.Services;

public sealed record DispatchWorkflowRequest(
    string WorkflowDefinitionId,
    string CorrelationId,
    IReadOnlyDictionary<string, object?> Input,
    string? PreferredInstanceId = null);

public sealed record DispatchWorkflowResult(
    bool Succeeded,
    string? WorkflowInstanceId,
    int? WorkflowVersion,
    string? ErrorMessage = null)
{
    public static DispatchWorkflowResult Success(string instanceId, int version) => new(true, instanceId, version, null);
    public static DispatchWorkflowResult Failure(string errorMessage) => new(false, null, null, errorMessage);
}

public sealed record ResumeWorkflowBookmarkRequest(
    string WorkflowInstanceId,
    string BookmarkId,
    IReadOnlyDictionary<string, object?>? Input = null);

public sealed record ResumeWorkflowBookmarkResult(
    bool Succeeded,
    bool BookmarkFound,
    string? ErrorMessage = null)
{
    public static ResumeWorkflowBookmarkResult Success() => new(true, true, null);
    public static ResumeWorkflowBookmarkResult NotFound(string? message = null) =>
        new(false, false, message ?? "Matching active workflow bookmark was not found.");
    public static ResumeWorkflowBookmarkResult Failure(string errorMessage) => new(false, true, errorMessage);
}

public interface IWorkflowDispatchGateway
{
    Task<DispatchWorkflowResult> DispatchLatestPublishedAsync(
        DispatchWorkflowRequest request,
        CancellationToken cancellationToken = default);

    Task<ResumeWorkflowBookmarkResult> ResumeBookmarkAsync(
        ResumeWorkflowBookmarkRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelWorkflowInstanceAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default);
}
