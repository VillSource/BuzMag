using Elsa.Common.Models;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Messages;
using Microsoft.Extensions.Logging;
using StartWorkflowRequest = Villsource.BuzMag.Workflows.Contracts.Services.StartWorkflowRequest;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Services;

/// <summary>
/// Starts published Elsa workflow instances with structured source, object type,
/// correlation, and optional context inputs.
/// </summary>
public sealed partial class WorkflowExecutionRunner(
    IWorkflowRuntime workflowRuntime,
    IWorkflowDefinitionStore workflowDefinitionStore,
    WorkflowsDbContext dbContext,
    ILogger<WorkflowExecutionRunner> logger)
    : IWorkflowExecutionRunner
{
    public async Task<StartWorkflowResult> StartWorkflowAsync(
        StartWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationError = Validate(request);
        if (validationError is not null)
        {
            return StartWorkflowResult.Failure(validationError);
        }

        string workflowId = request.WorkflowId.Trim();
        string correlationId = request.CorrelationId.Trim();
        string objectType = request.ObjectType.Trim();
        string sourceName = request.SourceName.Trim();
        string anchor = request.Author.Anchor.Trim();
        string? initiator = string.IsNullOrWhiteSpace(request.Author.Initiator)
            ? null
            : request.Author.Initiator.Trim();

        var definition = await workflowDefinitionStore
            .FindAsync(
                new WorkflowDefinitionFilter
                {
                    DefinitionId = workflowId,
                    VersionOptions = VersionOptions.Published
                },
                cancellationToken)
            .ConfigureAwait(false);

        if (definition is null)
        {
            LogWorkflowDefinitionNotFound(logger, workflowId, sourceName, objectType, correlationId);
            return StartWorkflowResult.Failure(
                $"Published workflow definition '{workflowId}' was not found.");
        }

        var runRequest = BuildRunRequest(
            workflowId,
            correlationId,
            objectType,
            sourceName,
            anchor,
            initiator,
            request.Context);

        var instantId = VillsourceId.Key;
        
        var workflowTask = WorkflowTask.Create(
            workflowDefinitionId: definition.DefinitionId,
            workflowVersion: definition.Version,
            workflowInstanceId: instantId,
            correlationId: correlationId,
            sourceName: sourceName,
            objectType: objectType,
            anchor: anchor,
            initiator: initiator,
            context: request.Context);

        await dbContext.WorkflowTasks.AddAsync(workflowTask, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var client = await workflowRuntime
            .CreateClientAsync(instantId, cancellationToken)
            .ConfigureAwait(false);


        var response = await client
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

    private static string? Validate(StartWorkflowRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.WorkflowId))
            return "WorkflowId is required.";
        if (string.IsNullOrWhiteSpace(request.CorrelationId))
            return "CorrelationId is required.";
        if (string.IsNullOrWhiteSpace(request.ObjectType))
            return "ObjectType is required.";
        if (string.IsNullOrWhiteSpace(request.SourceName))
            return "SourceName is required.";
        if (request.Author is null)
            return "Author is required.";
        if (string.IsNullOrWhiteSpace(request.Author.Anchor))
            return "Author.Anchor is required.";

        return null;
    }

    private static CreateAndRunWorkflowInstanceRequest BuildRunRequest(
        string workflowId,
        string correlationId,
        string objectType,
        string sourceName,
        string anchor,
        string? initiator,
        IReadOnlyDictionary<string, object?>? context)
    {
        var input = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [WorkflowInputKeys.SourceName] = sourceName,
            [WorkflowInputKeys.ObjectType] = objectType,
            [WorkflowInputKeys.CorrelationId] = correlationId,
            [WorkflowInputKeys.Anchor] = anchor,
            [WorkflowInputKeys.Context] = CopyContext(context)
        };

        if (initiator is not null)
        {
            input[WorkflowInputKeys.Initiator] = initiator;
        }

        return new CreateAndRunWorkflowInstanceRequest
        {
            WorkflowDefinitionHandle = WorkflowDefinitionHandle.ByDefinitionId(
                workflowId,
                VersionOptions.Published),
            CorrelationId = correlationId,
            Input = input
        };
    }

    private static Dictionary<string, object> CopyContext(IReadOnlyDictionary<string, object?>? context)
    {
        var copy = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (context is null)
        {
            return copy;
        }

        foreach (var entry in context.Where(e => e.Value is not null))
        {
            copy[entry.Key] = entry.Value!;
        }

        return copy;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message =
            "Published workflow definition {WorkflowId} was not found for {SourceName}/{ObjectType} (CorrelationId: {CorrelationId})")]
    private static partial void LogWorkflowDefinitionNotFound(
        ILogger logger,
        string workflowId,
        string sourceName,
        string objectType,
        string correlationId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message =
            "Started workflow {WorkflowId} v{WorkflowVersion} (InstanceId: {WorkflowInstanceId}) for {SourceName}/{ObjectType} (CorrelationId: {CorrelationId})")]
    private static partial void LogWorkflowStarted(
        ILogger logger,
        string workflowId,
        int workflowVersion,
        string workflowInstanceId,
        string sourceName,
        string objectType,
        string correlationId);
}
