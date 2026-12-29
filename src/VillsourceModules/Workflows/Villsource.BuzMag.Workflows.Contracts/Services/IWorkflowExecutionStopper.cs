namespace Villsource.BuzMag.Workflows.Contracts.Services;

/// <summary>
/// Cancels running Elsa workflow instances and records the cancellation state.
/// </summary>
public interface IWorkflowExecutionStopper
{
    Task<bool> CancelWorkflowAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default);
}
