using Villsource.BuzMag.Workflows.Contracts.Services;

namespace Villsource.BuzMag.Workflows.Services;

/// <summary>
/// Internal service that coordinates starting and cancelling Elsa workflow instances
/// via dedicated runner and stopper services.
/// </summary>
public sealed class WorkflowExecutionService(
    IWorkflowExecutionRunner workflowRunner,
    IWorkflowExecutionStopper workflowStopper)
    : IWorkflowExecutionService
{
    public Task<StartWorkflowResult> StartWorkflowAsync(
        StartWorkflowRequest request,
        CancellationToken cancellationToken = default) =>
        workflowRunner.StartWorkflowAsync(request, cancellationToken);

    public Task<bool> CancelWorkflowAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default) =>
        workflowStopper.CancelWorkflowAsync(workflowInstanceId, cancellationToken);
}
