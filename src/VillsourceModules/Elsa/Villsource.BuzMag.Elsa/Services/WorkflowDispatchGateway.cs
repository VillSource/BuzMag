using Elsa.Common.Models;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Filters;
using Elsa.Workflows.Runtime.Messages;
using Elsa.Workflows.Runtime.Options;
using Villsource.BuzMag.Elsa.Contracts.Services;

namespace Villsource.BuzMag.Elsa.Services;

public sealed class WorkflowDispatchGateway(
    IWorkflowRuntime workflowRuntime,
    IWorkflowDefinitionStore workflowDefinitionStore,
    IBookmarkStore bookmarkStore,
    IWorkflowResumer workflowResumer)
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

        var inputCopy = CopyNonNullEntries(request.Input);

        CreateAndRunWorkflowInstanceRequest runRequest = new()
        {
            WorkflowDefinitionHandle = WorkflowDefinitionHandle.ByDefinitionId(
                request.WorkflowDefinitionId,
                VersionOptions.Published),
            CorrelationId = request.CorrelationId,
            Input = inputCopy,
        };

        IWorkflowClient client = !string.IsNullOrWhiteSpace(request.PreferredInstanceId)
            ? await workflowRuntime.CreateClientAsync(request.PreferredInstanceId.Trim(), cancellationToken).ConfigureAwait(false)
            : await workflowRuntime.CreateClientAsync(cancellationToken).ConfigureAwait(false);

        RunWorkflowInstanceResponse result = await client
            .CreateAndRunInstanceAsync(runRequest, cancellationToken)
            .ConfigureAwait(false);

        return DispatchWorkflowResult.Success(result.WorkflowInstanceId, workflow.Version);
    }

    public async Task<ResumeWorkflowBookmarkResult> ResumeBookmarkAsync(
        ResumeWorkflowBookmarkRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.WorkflowInstanceId))
        {
            return ResumeWorkflowBookmarkResult.Failure("WorkflowInstanceId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.BookmarkId))
        {
            return ResumeWorkflowBookmarkResult.Failure("BookmarkId is required.");
        }

        string workflowInstanceId = request.WorkflowInstanceId.Trim();
        string bookmarkId = request.BookmarkId.Trim();

        BookmarkFilter filter = new()
        {
            WorkflowInstanceId = workflowInstanceId,
            BookmarkId = bookmarkId,
        };

        var storedBookmark = await bookmarkStore.FindAsync(filter, cancellationToken).ConfigureAwait(false);
        if (storedBookmark is null)
        {
            return ResumeWorkflowBookmarkResult.NotFound();
        }

        ResumeBookmarkOptions options = new()
        {
            Input = CopyNonNullEntries(request.Input),
        };

        IEnumerable<RunWorkflowInstanceResponse> results = await workflowResumer
            .ResumeAsync(filter, options, cancellationToken)
            .ConfigureAwait(false);

        return results.Any()
            ? ResumeWorkflowBookmarkResult.Success()
            : ResumeWorkflowBookmarkResult.NotFound();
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

    private static Dictionary<string, object> CopyNonNullEntries(IReadOnlyDictionary<string, object?>? source)
    {
        Dictionary<string, object> copy = new(StringComparer.OrdinalIgnoreCase);
        if (source is null)
        {
            return copy;
        }

        foreach (var entry in source.Where(e => e.Value is not null))
        {
            copy[entry.Key] = entry.Value!;
        }

        return copy;
    }
}
