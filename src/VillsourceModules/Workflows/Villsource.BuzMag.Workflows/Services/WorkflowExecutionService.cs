using Elsa.Common.Models;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Messages;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Services;
using StartWorkflowRequest = Villsource.BuzMag.Workflows.Contracts.Services.StartWorkflowRequest;

namespace Villsource.BuzMag.Workflows.Services;

/// <summary>
/// Internal service that starts published Elsa workflow instances with structured
/// source, object type, correlation, and optional context inputs.
/// </summary>
public sealed partial class WorkflowExecutionService(
    IWorkflowRuntime workflowRuntime,
    IWorkflowDefinitionStore workflowDefinitionStore,
    ILogger<WorkflowExecutionService> logger)
    : IWorkflowExecutionService
{
    public async Task<StartWorkflowResult> StartWorkflowAsync(
        StartWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.WorkflowId))
        {
            return StartWorkflowResult.Failure("WorkflowId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.CorrelationId))
        {
            return StartWorkflowResult.Failure("CorrelationId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.ObjectType))
        {
            return StartWorkflowResult.Failure("ObjectType is required.");
        }

        if (string.IsNullOrWhiteSpace(request.SourceName))
        {
            return StartWorkflowResult.Failure("SourceName is required.");
        }

        string workflowId = request.WorkflowId.Trim();
        string correlationId = request.CorrelationId.Trim();
        string objectType = request.ObjectType.Trim();
        string sourceName = request.SourceName.Trim();

        WorkflowDefinitionFilter filter = new()
        {
            DefinitionId = workflowId,
            VersionOptions = VersionOptions.Published
        };

        var definition = await workflowDefinitionStore
            .FindAsync(filter, cancellationToken)
            .ConfigureAwait(false);

        if (definition is null)
        {
            LogWorkflowDefinitionNotFound(logger, workflowId, sourceName, objectType, correlationId);
            return StartWorkflowResult.Failure(
                $"Published workflow definition '{workflowId}' was not found.");
        }

        var contextCopy = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (request.Context is not null)
        {
            foreach (var entry in request.Context.Where(e => e.Value is not null))
            {
                contextCopy[entry.Key] = entry.Value!;
            }
        }

        var input = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [WorkflowInputKeys.SourceName] = sourceName,
            [WorkflowInputKeys.ObjectType] = objectType,
            [WorkflowInputKeys.CorrelationId] = correlationId,
            [WorkflowInputKeys.Context] = contextCopy
        };

        CreateAndRunWorkflowInstanceRequest runRequest = new()
        {
            WorkflowDefinitionHandle = WorkflowDefinitionHandle.ByDefinitionId(
                workflowId,
                VersionOptions.Published),
            CorrelationId = correlationId,
            Input = input
        };

        IWorkflowClient client = await workflowRuntime
            .CreateClientAsync(cancellationToken)
            .ConfigureAwait(false);

        RunWorkflowInstanceResponse response = await client
            .CreateAndRunInstanceAsync(runRequest, cancellationToken)
            .ConfigureAwait(false);

        LogWorkflowStarted(
            logger,
            workflowId,
            definition.Version,
            response.WorkflowInstanceId,
            sourceName,
            objectType,
            correlationId);

        return StartWorkflowResult.Success(
            response.WorkflowInstanceId,
            definition.DefinitionId,
            definition.Version,
            correlationId);
    }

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

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Published workflow definition {WorkflowId} was not found for {SourceName}/{ObjectType} (CorrelationId: {CorrelationId})")]
    private static partial void LogWorkflowDefinitionNotFound(
        ILogger logger,
        string workflowId,
        string sourceName,
        string objectType,
        string correlationId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Started workflow {WorkflowId} v{WorkflowVersion} (InstanceId: {WorkflowInstanceId}) for {SourceName}/{ObjectType} (CorrelationId: {CorrelationId})")]
    private static partial void LogWorkflowStarted(
        ILogger logger,
        string workflowId,
        int workflowVersion,
        string workflowInstanceId,
        string sourceName,
        string objectType,
        string correlationId);
}
