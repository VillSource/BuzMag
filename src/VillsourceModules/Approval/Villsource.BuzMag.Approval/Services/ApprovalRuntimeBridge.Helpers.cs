using System.Collections.Frozen;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalRuntimeBridge
{
    private static readonly FrozenDictionary<string, ApprovalDocumentStatus> OutcomeTerminalStatusMap =
        new Dictionary<string, ApprovalDocumentStatus>(StringComparer.OrdinalIgnoreCase)
        {
            ["Approved"] = ApprovalDocumentStatus.Approved,
            [ApprovalBuiltInActions.Approve] = ApprovalDocumentStatus.Approved,
            ["Rejected"] = ApprovalDocumentStatus.Rejected,
            [ApprovalBuiltInActions.Reject] = ApprovalDocumentStatus.Rejected,
            ["Returned"] = ApprovalDocumentStatus.Returned,
            [ApprovalBuiltInActions.Return] = ApprovalDocumentStatus.Returned,
            ["Withdrawn"] = ApprovalDocumentStatus.Withdrawn,
            [ApprovalBuiltInActions.Withdraw] = ApprovalDocumentStatus.Withdrawn,
            ["Cancelled"] = ApprovalDocumentStatus.Cancelled,
            ["Cancel"] = ApprovalDocumentStatus.Cancelled,
            ["Faulted"] = ApprovalDocumentStatus.Faulted,
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private Task<ApprovalDocument?> LoadDocumentWithStagesAndReviewsAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken) =>
        dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    private static ApprovalStage? FindActivePendingStage(ApprovalDocument document) =>
        document.Stages
            .Where(s => s.Status == ApprovalStageStatus.Pending)
            .OrderByDescending(s => s.StageOrder)
            .FirstOrDefault();

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveStageApproversAsync(
        OpenApprovalStageRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Approvers is { Count: > 0 })
        {
            return approverResolverService.MergeAndDeduplicate(request.Approvers, null);
        }

        return await approverResolverService
            .ResolveManagerAsync(
                request.WorkflowInstanceId,
                ManagerApproverKind.EffectiveManager,
                ApprovalSubjectKind.Anchor,
                fallbackToOrgUnit: true,
                includeDelegates: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    private static void CancelPendingStagesAndReviews(ApprovalDocument document, DateTimeOffset nowUtc)
    {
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
    }

    private static ApprovalStage CreateAndAssignStage(
        ApprovalDocument document,
        OpenApprovalStageRequest request,
        IReadOnlyList<ApproverTargetDto> approvers,
        DateTimeOffset nowUtc)
    {
        using JsonDocument allowedActionsDoc = BuildAllowedActionsDocument(request);
        using JsonDocument shortCircuitDoc = BuildShortCircuitDocument(request);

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

        return stage;
    }

    private static JsonDocument BuildAllowedActionsDocument(OpenApprovalStageRequest request)
    {
        // When BookmarkId is null and no explicit Actions are supplied (StateMachine OpenReview + WaitAction pattern),
        // initialize AllowedActions to [] so only actions bound via BindStageActionTriggerAsync become clickable.
        bool isDeferredTriggerStage = string.IsNullOrWhiteSpace(request.BookmarkId) &&
                                      (request.Actions is null || request.Actions.Count == 0);

        return isDeferredTriggerStage
            ? JsonDocument.Parse("[]")
            : ApprovalActionMetadataHelper.BuildAllowedActionsJson(request.Actions, request.ActionMetadataJson);
    }

    private static JsonDocument BuildShortCircuitDocument(OpenApprovalStageRequest request)
    {
        IReadOnlyList<string>? shortCircuitSource = request.ShortCircuitActions ??
            (request.Mode is ApprovalStageMode.ParallelAll
                or ApprovalStageMode.ParallelQuorum
                or ApprovalStageMode.ParallelPercent
                ? [ApprovalBuiltInActions.Reject, ApprovalBuiltInActions.Return]
                : null);

        return ApprovalActionMetadataHelper.BuildStringArrayJson(shortCircuitSource);
    }

    private static (string? ActorUserId, string? ActorPersonRefId, string? Comment) ResolveFinalActorAndComment(
        ApprovalDocument document,
        string? requestedComment)
    {
        string? explicitComment = string.IsNullOrWhiteSpace(requestedComment) ? null : requestedComment;

        ApprovalReview? latestReview = document.Reviews
            .Where(r => r.Status == ApprovalReviewStatus.Reviewed)
            .OrderByDescending(r => r.ReviewedAtUtc)
            .FirstOrDefault();

        if (latestReview is null)
        {
            return (null, null, explicitComment);
        }

        return (
            latestReview.ActionedByUserId ?? latestReview.ReviewerUserId,
            latestReview.ActionedByPersonRefId ?? latestReview.ReviewerPersonRefId,
            explicitComment ?? latestReview.Comment);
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
            await AddAnchorRecipientAsync(recipients, document, cancellationToken).ConfigureAwait(false);
        }

        if (recipientKind is NoticeRecipientKind.Initiator or NoticeRecipientKind.Both)
        {
            AddInitiatorRecipient(recipients, document);
        }

        if (recipientKind == NoticeRecipientKind.SpecificTargets)
        {
            AddSpecificRecipients(recipients, customTargetUserIds);
        }

        return recipients;
    }

    private async Task AddAnchorRecipientAsync(
        HashSet<string> recipients,
        ApprovalDocument document,
        CancellationToken cancellationToken)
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

    private static void AddInitiatorRecipient(HashSet<string> recipients, ApprovalDocument document)
    {
        if (!string.IsNullOrWhiteSpace(document.InitiatorUserId))
        {
            recipients.Add(document.InitiatorUserId.Trim());
        }
    }

    private static void AddSpecificRecipients(
        HashSet<string> recipients,
        IReadOnlyCollection<string>? customTargetUserIds)
    {
        if (customTargetUserIds is null)
        {
            return;
        }

        foreach (string userId in customTargetUserIds.Where(u => !string.IsNullOrWhiteSpace(u)))
        {
            recipients.Add(userId.Trim());
        }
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

    private static ApprovalDocumentStatus MapOutcomeToTerminalStatus(string outcome) =>
        OutcomeTerminalStatusMap.GetValueOrDefault(outcome, ApprovalDocumentStatus.Approved);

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
