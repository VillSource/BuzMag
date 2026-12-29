using Elsa.Workflows;
using Elsa.Workflows.Runtime;
using Villsource.BuzMag.Workflows.Contracts.Services;

namespace Villsource.BuzMag.Workflows.Services;

/// <summary>
/// Cancels running Elsa workflow instances.
/// </summary>
public sealed class WorkflowExecutionStopper(IWorkflowRuntime workflowRuntime)
    : IWorkflowExecutionStopper
{
    public async Task<bool> CancelWorkflowAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(workflowInstanceId))
        {
            return false;
        }

        try
        {
            IWorkflowClient client = await workflowRuntime
                .CreateClientAsync(workflowInstanceId.Trim(), cancellationToken)
                .ConfigureAwait(false);

            var before = await client.ExportStateAsync(cancellationToken).ConfigureAwait(false);

            var after = before;
            if (before.Status != WorkflowStatus.Finished)
            {
                await client.CancelAsync(cancellationToken).ConfigureAwait(false);
                after = await client.ExportStateAsync(cancellationToken).ConfigureAwait(false);
            }

            return after is { Status: WorkflowStatus.Finished, SubStatus: WorkflowSubStatus.Cancelled };
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (KeyNotFoundException)
        {
            return false;
        }
    }
}
