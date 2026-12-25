using Elsa.Common.Models;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Messages;
using Villsource.BuzMag.Elsa.Contracts.Services;

namespace Villsource.BuzMag.Elsa.Services;

public sealed class WorkflowDispatchGateway(
    IWorkflowRuntime workflowRuntime,
    IWorkflowDefinitionStore workflowDefinitionStore)
    : IWorkflowDispatchGateway
{
    public async Task<DispatchWorkflowResult> DispatchLatestPublishedAsync(
        DispatchWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.WorkflowDefinitionId))
        {
            return DispatchWorkflowResult.Failure("WorkflowDefinitionId is required.");
        }

        WorkflowDefinitionFilter filter = new()
        {
            DefinitionId = request.WorkflowDefinitionId,
            VersionOptions = VersionOptions.Published,
        };

        var workflow = await workflowDefinitionStore.FindAsync(filter, cancellationToken).ConfigureAwait(false);
        if (workflow is null)
        {
            return DispatchWorkflowResult.Failure(
                $"Published workflow definition '{request.WorkflowDefinitionId}' was not found.");
        }

        var inputCopy = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (request.Input is not null)
        {
            foreach (var entry in request.Input.Where(e => e.Value is not null))
            {
                inputCopy[entry.Key] = entry.Value!;
            }
        }

        CreateAndRunWorkflowInstanceRequest runRequest = new()
        {
            WorkflowDefinitionHandle = WorkflowDefinitionHandle.ByDefinitionId(
                request.WorkflowDefinitionId,
                VersionOptions.Published),
            CorrelationId = request.CorrelationId,
            Input = inputCopy,
        };

        IWorkflowClient client = await workflowRuntime.CreateClientAsync(cancellationToken).ConfigureAwait(false);
        RunWorkflowInstanceResponse result = await client
            .CreateAndRunInstanceAsync(runRequest, cancellationToken)
            .ConfigureAwait(false);

        return DispatchWorkflowResult.Success(result.WorkflowInstanceId, workflow.Version);
    }

    public async Task<bool> CancelWorkflowInstanceAsync(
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
                .CreateClientAsync(workflowInstanceId, cancellationToken)
                .ConfigureAwait(false);

            await client.CancelAsync(cancellationToken).ConfigureAwait(false);
            return true;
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
