using Elsa.Common.Models;
using Elsa.Workflows;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Messages;
using Elsa.Workflows.State;
using FSH.Framework.Core.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Data;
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
    ILogger<WorkflowExecutionService> logger,
    WorkflowsDbContext db,
    ICurrentUser user)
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

        string? ContextText(string key) =>
            contextCopy.TryGetValue(key, out var value) && value.ToString()?.Trim() is { Length: > 0 } text ? text : null;

        Guid initiator = ContextText(WorkflowTaskContextKeys.InitiatorUserId) is { } initiatorText
            ? ParseUserId(initiatorText) : user.GetUserId();
        Guid owner = ContextText(WorkflowTaskContextKeys.OwnerUserId) is { } ownerText
            ? ParseUserId(ownerText) : initiator;
        if (owner == Guid.Empty || initiator == Guid.Empty)
            return StartWorkflowResult.Failure("Document owner and initiator must be valid identity user IDs.");

        const string duplicate = "This document has already been submitted with this correlation ID.";
        if (await db.Documents(owner, initiator, correlationId, sourceName, objectType)
            .AnyAsync(cancellationToken).ConfigureAwait(false))
            return StartWorkflowResult.Failure(duplicate);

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
            Properties = new Dictionary<string, object>
            {
                ["documentOwner"] = owner.ToString(),
                ["documentInitiator"] = initiator.ToString(),
                ["documentSource"] = sourceName,
                ["documentType"] = objectType
            },
            Input = input
        };

        IWorkflowClient client = await workflowRuntime
            .CreateClientAsync(cancellationToken)
            .ConfigureAwait(false);

        // Elsa can run Notify For Action synchronously in another scope.
        var document = new WorkflowDocumentTask
        {
            InstanceId = client.WorkflowInstanceId, DefinitionId = definition.DefinitionId, WorkflowVersion = definition.Version,
            OwnerUserId = owner, InitiatorUserId = initiator, CorrelationId = correlationId,
            SourceName = sourceName, ObjectType = objectType,
            DocumentId = ContextText(WorkflowTaskContextKeys.DocumentId) ?? correlationId,
            DocumentNumber = ContextText(WorkflowTaskContextKeys.DocumentNumber),
            Title = ContextText(WorkflowTaskContextKeys.Title) ?? correlationId
        };
        if (!await db.TryInsertDocumentAsync(document, cancellationToken).ConfigureAwait(false))
            return StartWorkflowResult.Failure(duplicate);
        db.Entry(document).State = EntityState.Detached;

        RunWorkflowInstanceResponse response;
        try
        {
            response = await client.CreateAndRunInstanceAsync(runRequest, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // A failed dispatch is not evidence of a forced cancellation.
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            db.UserActionLogs.Add(document.Log("StartFailed"));
            await db.SaveChangesAsync(cleanup.Token).ConfigureAwait(false);
            throw;
        }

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

    private static Guid ParseUserId(string value) => Guid.TryParse(value, out Guid id) ? id : Guid.Empty;

    public async Task<bool> CancelWorkflowAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(workflowInstanceId))
        {
            return false;
        }

        WorkflowState state;
        try
        {
            IWorkflowClient client = await workflowRuntime
                .CreateClientAsync(workflowInstanceId.Trim(), cancellationToken)
                .ConfigureAwait(false);

            var before = await client.ExportStateAsync(cancellationToken).ConfigureAwait(false);
            if (before is null || before.Status == WorkflowStatus.Finished) return false;

            await client.CancelAsync(cancellationToken).ConfigureAwait(false);
            var after = await client.ExportStateAsync(cancellationToken).ConfigureAwait(false);
            if (after is not { Status: WorkflowStatus.Finished, SubStatus: WorkflowSubStatus.Cancelled }) return false;
            state = after;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (KeyNotFoundException)
        {
            return false;
        }

        // Elsa has committed. Finish recording the result even if the caller disconnects.
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await RecordCancellationAsync(state, cleanup.Token).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The worker may have retired the wait between reading it and saving the cancellation.
            db.ChangeTracker.Clear();
            await RecordCancellationAsync(state, cleanup.Token).ConfigureAwait(false);
        }
        return true;
    }

    private async Task RecordCancellationAsync(WorkflowState state, CancellationToken ct)
    {
        const string reason = "Workflow cancelled by request";
        var documents = await db.Tasks.Where(t => t.InstanceId == state.Id && t.CancelledAtUtc == null)
            .ToListAsync(ct).ConfigureAwait(false);
        foreach (var document in documents)
            db.UserActionLogs.Add(document.Cancel(reason));

        var pending = await db.Assignments.Where(t => t.InstanceId == state.Id && t.Status == "Pending")
            .ToListAsync(ct).ConfigureAwait(false);
        foreach (var assignment in pending)
        {
            if (assignment.AttemptId is { } attempt)
            {
                if (state.Properties.ContainsKey($"task-response:{assignment.Id}"))
                {
                    assignment.Complete();
                    db.UserActionLogs.Add(UserActionLog.Lifecycle(assignment, "Completed", attempt));
                    continue;
                }
                assignment.Release();
            }
            assignment.Cancel(reason);
            db.UserActionLogs.Add(UserActionLog.Lifecycle(assignment, "Cancelled"));
        }
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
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
