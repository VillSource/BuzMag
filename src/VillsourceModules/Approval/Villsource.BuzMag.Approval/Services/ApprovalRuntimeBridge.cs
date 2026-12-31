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
using Villsource.BuzMag.People.Contracts.Services.Dtos;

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

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == request.WorkflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"ApprovalDocument for WorkflowInstanceId '{request.WorkflowInstanceId}' was not found.");
        }

        if (document.IsTerminal)
        {
            LogCannotOpenStageOnTerminalDocument(document.ReferenceId, document.Status);
            return new OpenApprovalStageResult(string.Empty, HasApprovers: false, AssignedCount: 0);
        }

        IReadOnlyList<ApproverTargetDto> approvers = request.Approvers is { Count: > 0 }
            ? approverResolverService.MergeAndDeduplicate(request.Approvers, null)
            : await approverResolverService
                .ResolveManagerAsync(
                    request.WorkflowInstanceId,
                    ManagerApproverKind.EffectiveManager,
                    ApprovalSubjectKind.Anchor,
                    fallbackToOrgUnit: true,
                    includeDelegates: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

        if (approvers.Count == 0)
        {
            LogStageOpenedWithNoApprovers(document.ReferenceId, request.StageName);
            return new OpenApprovalStageResult(string.Empty, HasApprovers: false, AssignedCount: 0);
        }

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        // Close any stale pending stage/reviews before opening the new stage so inbox items stay clean.
        foreach (ApprovalStage existingPendingStage in document.Stages.Where(s => s.Status == ApprovalStageStatus.Pending))
        {
            existingPendingStage.CancelStage(nowUtc);
            foreach (ApprovalReview existingPendingReview in document.Reviews.Where(
                         r => r.ApprovalStageId == existingPendingStage.Id && r.Status == ApprovalReviewStatus.Pending))
            {
                existingPendingReview.MarkCancelled(nowUtc);
            }
        }

        // When BookmarkId is null and no explicit Actions are supplied (StateMachine OpenReview + WaitAction pattern),
        // initialize AllowedActions to [] so only actions bound via BindStageActionTriggerAsync become clickable.
        using JsonDocument allowedActionsDoc = string.IsNullOrWhiteSpace(request.BookmarkId) &&
                                               (request.Actions is null || request.Actions.Count == 0)
            ? JsonDocument.Parse("[]")
            : ApprovalActionMetadataHelper.BuildAllowedActionsJson(request.Actions, request.ActionMetadataJson);

        IReadOnlyList<string>? shortCircuitSource = request.ShortCircuitActions ??
            (request.Mode is ApprovalStageMode.ParallelAll
                or ApprovalStageMode.ParallelQuorum
                or ApprovalStageMode.ParallelPercent
                ? [ApprovalBuiltInActions.Reject, ApprovalBuiltInActions.Return]
                : null);

        using JsonDocument shortCircuitDoc = ApprovalActionMetadataHelper.BuildStringArrayJson(shortCircuitSource);

        (int requiredCount, decimal? requiredPercent) = ComputeQuorumRequirements(
            request.Mode,
            approvers.Count,
            request.RequiredCount,
            request.RequiredPercent);

        DateTimeOffset? dueAtUtc = request.DueHours is > 0
            ? nowUtc.AddHours(request.DueHours.Value)
            : null;

        ApprovalStage stage = document.OpenStage(
            stageName: request.StageName,
            instructions: request.Instructions,
            mode: request.Mode,
            requiredCount: requiredCount,
            requiredPercent: requiredPercent,
            shortCircuitActions: shortCircuitDoc,
            allowedActions: allowedActionsDoc,
            allowWithdrawal: request.AllowWithdrawal,
            bookmarkId: request.BookmarkId,
            nowUtc: nowUtc,
            dueAtUtc: dueAtUtc);

        foreach (ApproverTargetDto approver in approvers)
        {
            document.AssignReviewer(stage, approver, dueAtUtc, nowUtc);
        }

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

        ApprovalStage? activeStage = document.Stages
            .Where(s => s.Status == ApprovalStageStatus.Pending)
            .OrderByDescending(s => s.StageOrder)
            .FirstOrDefault();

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

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == request.WorkflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return false;
        }

        ApprovalStage? activeStage = document.Stages
            .Where(s => s.Status == ApprovalStageStatus.Pending)
            .OrderByDescending(s => s.StageOrder)
            .FirstOrDefault();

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

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == request.WorkflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return;
        }

        string outcome = request.Outcome.Trim();
        ApprovalDocumentStatus terminalStatus = MapOutcomeToTerminalStatus(outcome);

        ApprovalReview? latestReview = document.Reviews
            .Where(r => r.Status == ApprovalReviewStatus.Reviewed)
            .OrderByDescending(r => r.ReviewedAtUtc)
            .FirstOrDefault();

        string? finalActorUserId = latestReview?.ActionedByUserId ?? latestReview?.ReviewerUserId;
        string? finalActorPersonRefId = latestReview?.ActionedByPersonRefId ?? latestReview?.ReviewerPersonRefId;
        string? finalComment = !string.IsNullOrWhiteSpace(request.Comment)
            ? request.Comment
            : latestReview?.Comment;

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

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);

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

    private async Task<HashSet<string>> ResolveNoticeRecipientsAsync(
        ApprovalDocument document,
        NoticeRecipientKind recipientKind,
        IReadOnlyCollection<string>? customTargetUserIds,
        CancellationToken cancellationToken)
    {
        var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (recipientKind is NoticeRecipientKind.Anchor or NoticeRecipientKind.Both)
        {
            string? anchorUserId = document.AnchorUserId;
            if (string.IsNullOrWhiteSpace(anchorUserId))
            {
                PersonDirectoryDto? anchorPerson = await peopleDirectoryService
                    .GetPersonByRefIdAsync(document.AnchorPersonRefId, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
                anchorUserId = anchorPerson?.UserId;
            }

            if (!string.IsNullOrWhiteSpace(anchorUserId))
            {
                recipients.Add(anchorUserId.Trim());
            }
        }

        if (recipientKind is NoticeRecipientKind.Initiator or NoticeRecipientKind.Both &&
            !string.IsNullOrWhiteSpace(document.InitiatorUserId))
        {
            recipients.Add(document.InitiatorUserId.Trim());
        }

        if (recipientKind == NoticeRecipientKind.SpecificTargets && customTargetUserIds is not null)
        {
            foreach (string userId in customTargetUserIds.Where(u => !string.IsNullOrWhiteSpace(u)))
            {
                recipients.Add(userId.Trim());
            }
        }

        return recipients;
    }

    private static (int RequiredCount, decimal? RequiredPercent) ComputeQuorumRequirements(
        ApprovalStageMode mode,
        int approverCount,
        int requestedRequiredCount,
        decimal? requestedRequiredPercent)
    {
        return mode switch
        {
            ApprovalStageMode.Single or ApprovalStageMode.FirstResponder => (1, null),
            ApprovalStageMode.ParallelAll or ApprovalStageMode.ParallelCollectAll => (approverCount, null),
            ApprovalStageMode.ParallelQuorum => (
                Math.Clamp(requestedRequiredCount <= 0 ? 1 : requestedRequiredCount, 1, approverCount),
                null),
            ApprovalStageMode.ParallelPercent => ComputePercentQuorum(approverCount, requestedRequiredPercent),
            _ => (1, null),
        };
    }

    private static (int RequiredCount, decimal? RequiredPercent) ComputePercentQuorum(
        int approverCount,
        decimal? requestedPercent)
    {
        decimal clampedPercent = Math.Clamp(requestedPercent ?? 50m, 1m, 100m);
        int required = (int)Math.Ceiling(approverCount * clampedPercent / 100m);
        return (Math.Clamp(required, 1, approverCount), clampedPercent);
    }

    private static ApprovalDocumentStatus MapOutcomeToTerminalStatus(string outcome)
    {
        if (string.Equals(outcome, "Approved", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(outcome, ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase))
        {
            return ApprovalDocumentStatus.Approved;
        }

        if (string.Equals(outcome, "Rejected", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(outcome, ApprovalBuiltInActions.Reject, StringComparison.OrdinalIgnoreCase))
        {
            return ApprovalDocumentStatus.Rejected;
        }

        if (string.Equals(outcome, "Returned", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(outcome, ApprovalBuiltInActions.Return, StringComparison.OrdinalIgnoreCase))
        {
            return ApprovalDocumentStatus.Returned;
        }

        if (string.Equals(outcome, "Withdrawn", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(outcome, ApprovalBuiltInActions.Withdraw, StringComparison.OrdinalIgnoreCase))
        {
            return ApprovalDocumentStatus.Withdrawn;
        }

        if (string.Equals(outcome, "Cancelled", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(outcome, "Cancel", StringComparison.OrdinalIgnoreCase))
        {
            return ApprovalDocumentStatus.Cancelled;
        }

        if (string.Equals(outcome, "Faulted", StringComparison.OrdinalIgnoreCase))
        {
            return ApprovalDocumentStatus.Faulted;
        }

        return ApprovalDocumentStatus.Approved;
    }

    private static JsonDocument? TryParseJsonDocument(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "ApprovalDocument was not found for WorkflowInstanceId {WorkflowInstanceId}.")]
    private partial void LogDocumentNotFound(string workflowInstanceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped opening stage on terminal ApprovalDocument {DocumentRefId} (Status={Status}).")]
    private partial void LogCannotOpenStageOnTerminalDocument(string documentRefId, ApprovalDocumentStatus status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stage '{StageName}' on ApprovalDocument {DocumentRefId} resolved zero approvers; returning HasApprovers=false.")]
    private partial void LogStageOpenedWithNoApprovers(string documentRefId, string stageName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened stage {StageRefId} ('{StageName}', Mode={Mode}) on ApprovalDocument {DocumentRefId} with {AssignedCount} reviewer(s).")]
    private partial void LogStageOpened(string documentRefId, string stageRefId, string stageName, ApprovalStageMode mode, int assignedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped binding action trigger '{Action}' because WorkflowInstanceId {WorkflowInstanceId} was not found or is terminal.")]
    private partial void LogBindTriggerSkipped(string workflowInstanceId, string action);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped binding action trigger '{Action}' because ApprovalDocument {DocumentRefId} has no pending stage.")]
    private partial void LogBindTriggerNoPendingStage(string documentRefId, string action);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Bound action trigger '{Action}' (BookmarkId={BookmarkId}) on stage {StageRefId} of ApprovalDocument {DocumentRefId}.")]
    private partial void LogActionTriggerBound(string documentRefId, string stageRefId, string action, string bookmarkId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Escalated stage {StageRefId} on ApprovalDocument {DocumentRefId} to {FallbackCount} fallback reviewer(s).")]
    private partial void LogStageEscalated(string documentRefId, string stageRefId, int fallbackCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Completed ApprovalDocument {DocumentRefId} with Outcome='{Outcome}', Status={Status}.")]
    private partial void LogDocumentCompleted(string documentRefId, string outcome, ApprovalDocumentStatus status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Engine termination safety net finalized ApprovalDocument {DocumentRefId} as {Status} (IsFaulted={IsFaulted}, IsCancelled={IsCancelled}).")]
    private partial void LogSafetyNetApplied(string documentRefId, ApprovalDocumentStatus status, bool isFaulted, bool isCancelled);
}
