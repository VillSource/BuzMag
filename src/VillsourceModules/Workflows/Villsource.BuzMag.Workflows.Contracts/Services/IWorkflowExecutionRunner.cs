namespace Villsource.BuzMag.Workflows.Contracts.Services;

/// <summary>
/// Starts published Elsa workflow instances with structured source, object type,
/// correlation, and optional context inputs.
/// </summary>
public interface IWorkflowExecutionRunner
{
    Task<StartWorkflowResult> StartWorkflowAsync(
        StartWorkflowRequest request,
        CancellationToken cancellationToken = default);
}
