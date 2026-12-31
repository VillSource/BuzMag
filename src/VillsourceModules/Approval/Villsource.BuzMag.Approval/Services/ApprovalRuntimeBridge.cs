using System.Text.Json;
using FSH.Framework.Core.Domain;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalRuntimeBridge(
    ApprovalDbContext dbContext,
    IApproverResolverService approverResolverService,
    IPeopleDirectoryService peopleDirectoryService,
    IPublisher publisher,
    ILogger<ApprovalRuntimeBridge> logger) : IApprovalRuntimeBridge
{
    public async Task<ApprovalExecutionContextDto?> GetExecutionContextAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        return await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.WorkflowInstanceId == workflowInstanceId)
            .Select(x => new ApprovalExecutionContextDto(
                x.ReferenceId,
                x.Source,
                x.DocumentType,
                x.DocumentNo,
                x.AnchorPersonRefId,
                x.AnchorUserId,
                x.InitiatorPersonRefId,
                x.InitiatorUserId,
                x.IsOnBehalf))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<(bool Found, object? Value)> ReadPayloadFieldAsync(
        string workflowInstanceId,
        string path,
        PayloadValueType valueType,
        object? defaultValue = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        JsonDocument? payload = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.WorkflowInstanceId == workflowInstanceId)
            .Select(x => x.Payload)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (payload is null)
        {
            return (false, defaultValue);
        }

        return ApprovalPayloadHelper.TryExtractByPath(payload.RootElement, path, valueType, defaultValue);
    }

    public async Task<OpenApprovalStageResult> OpenStageAsync(
        OpenApprovalStageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.WorkflowInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.StageName);

        ApprovalDocument? document = await LoadDocumentWithStagesAndReviewsAsync(
            request.WorkflowInstanceId,
            cancellationToken).ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"ApprovalDocument for WorkflowInstanceId '{request.WorkflowInstanceId}' was not found.");
        }

        if (document.IsTerminal)
        {
            LogCannotOpenStageOnTerminalDocument(document.ReferenceId, document.Status);
            return new OpenApprovalStageResult(string.Empty, HasApprovers: false, AssignedCount: 0);
        }

        IReadOnlyList<ApproverTargetDto> approvers = await ResolveStageApproversAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (approvers.Count == 0)
        {
            LogStageOpenedWithNoApprovers(document.ReferenceId, request.StageName);
            return new OpenApprovalStageResult(string.Empty, HasApprovers: false, AssignedCount: 0);
        }

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
        CancelPendingStagesAndReviews(document, nowUtc);
        ApprovalStage stage = CreateAndAssignStage(document, request, approvers, nowUtc);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        LogStageOpened(document.ReferenceId, stage.ReferenceId, stage.StageName, stage.Mode, approvers.Count);

        return new OpenApprovalStageResult(stage.ReferenceId, HasApprovers: true, AssignedCount: approvers.Count);
    }

    public async Task BindStageActionTriggerAsync(
        BindStageActionTriggerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.WorkflowInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Action);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.BookmarkId);

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == request.WorkflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            LogBindTriggerSkipped(request.WorkflowInstanceId, request.Action);
            return;
        }

        ApprovalStage? activeStage = FindActivePendingStage(document);

        if (activeStage is null)
        {
            LogBindTriggerNoPendingStage(document.ReferenceId, request.Action);
            return;
        }

        using JsonDocument mergedActions = ApprovalActionMetadataHelper.MergeActionTrigger(
            activeStage.AllowedActions,
            request.Action,
            request.ActionMetadataJson,
            request.BookmarkId);

        activeStage.UpdateAllowedActionsAndBookmark(mergedActions, bookmarkId: null);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        LogActionTriggerBound(document.ReferenceId, activeStage.ReferenceId, request.Action, request.BookmarkId);
    }

    public async Task SetDocumentStatusAsync(
        string workflowInstanceId,
        string businessStatus,
        string? stageName = null,
        bool notifySource = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(businessStatus);

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            LogDocumentNotFound(workflowInstanceId);
            return;
        }

        document.SetBusinessStatus(
            businessStatus: businessStatus,
            stageName: stageName,
            actorUserId: null,
            actorPersonRefId: null,
            comment: null,
            notifySource: notifySource,
            nowUtc: DateTimeOffset.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> EscalateActiveStageAsync(
        EscalateStageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.WorkflowInstanceId);

        ApprovalDocument? document = await LoadDocumentWithStagesAndReviewsAsync(
            request.WorkflowInstanceId,
            cancellationToken).ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return false;
        }

        ApprovalStage? activeStage = FindActivePendingStage(document);

        if (activeStage is null)
        {
            return false;
        }

        IReadOnlyList<ApproverTargetDto> fallbacks = approverResolverService.MergeAndDeduplicate(
            request.FallbackApprovers,
            null);

        if (fallbacks.Count == 0)
        {
            return false;
        }

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        foreach (ApprovalReview pendingReview in document.Reviews.Where(
                     r => r.ApprovalStageId == activeStage.Id && r.Status == ApprovalReviewStatus.Pending))
        {
            pendingReview.MarkReassigned(nowUtc);
        }

        foreach (ApproverTargetDto fallback in fallbacks)
        {
            document.AssignReviewer(activeStage, fallback, activeStage.DueAtUtc, nowUtc);
        }

        document.AppendLog(
            eventType: ApprovalLogEventType.Escalated,
            nowUtc: nowUtc,
            stageId: activeStage.Id,
            comment: string.IsNullOrWhiteSpace(request.Reason)
                ? $"Escalated stage '{activeStage.StageName}' to {fallbacks.Count} fallback reviewer(s)."
                : request.Reason);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        LogStageEscalated(document.ReferenceId, activeStage.ReferenceId, fallbacks.Count);
        return true;
    }

    public async Task AppendSystemLogAsync(
        string workflowInstanceId,
        string action,
        string note,
        string? dataJson = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            LogDocumentNotFound(workflowInstanceId);
            return;
        }

        using JsonDocument? dataDoc = TryParseJsonDocument(dataJson);

        document.AppendLog(
            eventType: ApprovalLogEventType.AutoDecision,
            nowUtc: DateTimeOffset.UtcNow,
            action: string.IsNullOrWhiteSpace(action) ? null : action,
            comment: string.IsNullOrWhiteSpace(note) ? null : note,
            data: dataDoc);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SendNoticeAsync(
        string workflowInstanceId,
        NoticeRecipientKind recipientKind,
        IReadOnlyCollection<string>? customTargetUserIds,
        string title,
        string message,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            LogDocumentNotFound(workflowInstanceId);
            return;
        }

        HashSet<string> recipientUserIds = await ResolveNoticeRecipientsAsync(
            document,
            recipientKind,
            customTargetUserIds,
            cancellationToken).ConfigureAwait(false);

        if (recipientUserIds.Count == 0)
        {
            return;
        }

        foreach (string recipientUserId in recipientUserIds)
        {
            document.RequestNotice(recipientUserId, title, message);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        // If no EF-tracked column changed, EF Core may skip SavedChangesAsync; flush any remaining events once.
        if (document.DomainEvents.Count > 0)
        {
            IDomainEvent[] pendingEvents = [.. document.DomainEvents];
            document.ClearDomainEvents();

            foreach (IDomainEvent domainEvent in pendingEvents)
            {
                await publisher.Publish(domainEvent, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public async Task CompleteDocumentAsync(
        CompleteApprovalDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.WorkflowInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Outcome);

        ApprovalDocument? document = await LoadDocumentWithStagesAndReviewsAsync(
            request.WorkflowInstanceId,
            cancellationToken).ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return;
        }

        string outcome = request.Outcome.Trim();
        ApprovalDocumentStatus terminalStatus = MapOutcomeToTerminalStatus(outcome);
        (string? finalActorUserId, string? finalActorPersonRefId, string? finalComment) =
            ResolveFinalActorAndComment(document, request.Comment);

        using JsonDocument? resultPayload = TryParseJsonDocument(request.ResultPayloadJson);

        document.Complete(
            outcome: outcome,
            terminalStatus: terminalStatus,
            actorUserId: finalActorUserId,
            actorPersonRefId: finalActorPersonRefId,
            comment: finalComment,
            resultPayload: resultPayload,
            nowUtc: DateTimeOffset.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        LogDocumentCompleted(document.ReferenceId, outcome, terminalStatus);
    }

    public async Task HandleEngineTerminationSafetyNetAsync(
        string workflowInstanceId,
        bool isFaulted,
        bool isCancelled,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        ApprovalDocument? document = await LoadDocumentWithStagesAndReviewsAsync(
            workflowInstanceId,
            cancellationToken).ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return;
        }

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        if (isFaulted)
        {
            document.MarkFaulted(reason ?? "Workflow instance faulted unexpectedly.", nowUtc);
        }
        else if (isCancelled)
        {
            document.Cancel(null, null, null, reason ?? "Workflow instance was cancelled.", nowUtc);
        }
        else
        {
            document.Complete(
                outcome: "Completed",
                terminalStatus: ApprovalDocumentStatus.Approved,
                actorUserId: null,
                actorPersonRefId: null,
                comment: reason ?? "Workflow instance completed.",
                resultPayload: null,
                nowUtc: nowUtc);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        LogSafetyNetApplied(document.ReferenceId, document.Status, isFaulted, isCancelled);
    }
}
