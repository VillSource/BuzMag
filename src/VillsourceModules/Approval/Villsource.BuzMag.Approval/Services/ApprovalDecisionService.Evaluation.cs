using System.Net;
using System.Text.Json;
using FSH.Framework.Core.Exceptions;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services.Internal;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalDecisionService
{
    private static StageEvaluationResult EvaluateStageCompletion(
        ApprovalDocument document,
        ApprovalStage activeStage,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        StageTally tally = TallyStageReviews(document, activeStage);
        HashSet<string> shortCircuitActions = ApprovalActionMetadataHelper.ParseStringSet(activeStage.ShortCircuitActions);

        return activeStage.Mode switch
        {
            ApprovalStageMode.Single or ApprovalStageMode.FirstResponder =>
                EvaluateSingleOrFirstResponderStage(tally, actionTaken, nowUtc),
            ApprovalStageMode.ParallelAll =>
                EvaluateParallelAllStage(tally, shortCircuitActions, actionTaken, nowUtc),
            ApprovalStageMode.ParallelQuorum or ApprovalStageMode.ParallelPercent =>
                EvaluateParallelQuorumStage(activeStage, tally, shortCircuitActions, actionTaken, nowUtc),
            ApprovalStageMode.ParallelCollectAll =>
                EvaluateParallelCollectAllStage(tally, actionTaken),
            _ =>
                EvaluateSingleOrFirstResponderStage(tally, actionTaken, nowUtc),
        };
    }

    private static StageTally TallyStageReviews(ApprovalDocument document, ApprovalStage activeStage)
    {
        // Exclude Reassigned/Expired/Cancelled reviews from earlier escalations on the same stage.
        List<ApprovalReview> activeReviews = document.Reviews
            .Where(r => r.ApprovalStageId == activeStage.Id &&
                        r.Status is ApprovalReviewStatus.Pending or ApprovalReviewStatus.Reviewed or ApprovalReviewStatus.Superseded)
            .ToList();

        List<ApprovalReview> reviewed = activeReviews
            .Where(r => r.Status == ApprovalReviewStatus.Reviewed)
            .ToList();

        List<ApprovalReview> pending = activeReviews
            .Where(r => r.Status == ApprovalReviewStatus.Pending)
            .ToList();

        int approvedCount = reviewed.Count(r => IsPositiveDecision(r.Decision));
        int rejectedCount = reviewed.Count(r => string.Equals(r.Decision, ApprovalBuiltInActions.Reject, StringComparison.OrdinalIgnoreCase));
        int returnedCount = reviewed.Count(r => string.Equals(r.Decision, ApprovalBuiltInActions.Return, StringComparison.OrdinalIgnoreCase));

        return new StageTally(
            TotalCount: activeReviews.Count,
            ReviewedCount: reviewed.Count,
            ApprovedCount: approvedCount,
            RejectedCount: rejectedCount,
            ReturnedCount: returnedCount,
            PendingReviews: pending);
    }

    private static StageEvaluationResult EvaluateSingleOrFirstResponderStage(
        StageTally tally,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        SupersedePending(tally.PendingReviews, nowUtc);
        return new StageEvaluationResult(true, actionTaken, tally.ApprovedCount, tally.RejectedCount);
    }

    private static StageEvaluationResult EvaluateParallelAllStage(
        StageTally tally,
        HashSet<string> shortCircuitActions,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        if (shortCircuitActions.Contains(actionTaken))
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            return new StageEvaluationResult(true, actionTaken, tally.ApprovedCount, tally.RejectedCount);
        }

        if (tally.PendingReviews.Count == 0)
        {
            string outcome = tally.ApprovedCount == tally.ReviewedCount
                ? ApprovalBuiltInActions.Approve
                : SelectMostSevereNonApproveOutcome(tally.RejectedCount, tally.ReturnedCount, actionTaken);
            return new StageEvaluationResult(true, outcome, tally.ApprovedCount, tally.RejectedCount);
        }

        return new StageEvaluationResult(false, null, tally.ApprovedCount, tally.RejectedCount);
    }

    private static StageEvaluationResult EvaluateParallelQuorumStage(
        ApprovalStage activeStage,
        StageTally tally,
        HashSet<string> shortCircuitActions,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        int requiredApprovals = ComputeRequiredApprovals(activeStage, tally.TotalCount);

        if (shortCircuitActions.Contains(actionTaken))
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            return new StageEvaluationResult(true, actionTaken, tally.ApprovedCount, tally.RejectedCount);
        }

        if (tally.ApprovedCount >= requiredApprovals)
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            return new StageEvaluationResult(true, ApprovalBuiltInActions.Approve, tally.ApprovedCount, tally.RejectedCount);
        }

        // Quorum can no longer be reached mathematically — finish immediately to avoid deadlock.
        if (tally.ApprovedCount + tally.PendingReviews.Count < requiredApprovals)
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            string failureOutcome = SelectMostSevereNonApproveOutcome(tally.RejectedCount, tally.ReturnedCount, actionTaken);
            return new StageEvaluationResult(true, failureOutcome, tally.ApprovedCount, tally.RejectedCount);
        }

        return new StageEvaluationResult(false, null, tally.ApprovedCount, tally.RejectedCount);
    }

    private static int ComputeRequiredApprovals(ApprovalStage activeStage, int totalCount)
    {
        int maxRequired = Math.Max(1, totalCount);
        if (activeStage.Mode == ApprovalStageMode.ParallelPercent && activeStage.RequiredPercent.HasValue)
        {
            return Math.Clamp(
                (int)Math.Ceiling(totalCount * activeStage.RequiredPercent.Value / 100m),
                1,
                maxRequired);
        }

        int targetCount = activeStage.RequiredCount <= 0 ? 1 : activeStage.RequiredCount;
        return Math.Clamp(targetCount, 1, maxRequired);
    }

    private static StageEvaluationResult EvaluateParallelCollectAllStage(
        StageTally tally,
        string actionTaken)
    {
        if (tally.PendingReviews.Count > 0)
        {
            return new StageEvaluationResult(false, null, tally.ApprovedCount, tally.RejectedCount);
        }

        string collectAllOutcome = SelectCollectAllOutcome(tally, actionTaken);
        return new StageEvaluationResult(true, collectAllOutcome, tally.ApprovedCount, tally.RejectedCount);
    }

    private static string SelectCollectAllOutcome(StageTally tally, string actionTaken)
    {
        if (tally.ApprovedCount > tally.RejectedCount && tally.ReturnedCount == 0)
        {
            return ApprovalBuiltInActions.Approve;
        }

        if (tally.ReturnedCount > 0 && tally.RejectedCount == 0)
        {
            return ApprovalBuiltInActions.Return;
        }

        if (tally.RejectedCount > 0)
        {
            return ApprovalBuiltInActions.Reject;
        }

        return actionTaken;
    }

    private static void SupersedePending(List<ApprovalReview> pendingReviews, DateTimeOffset nowUtc)
    {
        foreach (ApprovalReview review in pendingReviews)
        {
            review.MarkSuperseded(nowUtc);
        }
    }

    private static bool IsPositiveDecision(string? decision) =>
        string.Equals(decision, ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(decision, ApprovalBuiltInActions.Acknowledge, StringComparison.OrdinalIgnoreCase);

    private static string SelectMostSevereNonApproveOutcome(int rejectedCount, int returnedCount, string fallbackAction)
    {
        if (rejectedCount > 0)
        {
            return ApprovalBuiltInActions.Reject;
        }

        if (returnedCount > 0)
        {
            return ApprovalBuiltInActions.Return;
        }

        return fallbackAction;
    }

    private static string SerializeStageReviewsSnapshot(ApprovalDocument document, Guid stageId)
    {
        var snapshot = document.Reviews
            .Where(r => r.ApprovalStageId == stageId && r.Status == ApprovalReviewStatus.Reviewed)
            .OrderBy(r => r.ReviewedAtUtc)
            .Select(r => new
            {
                reviewRefId = r.ReferenceId,
                reviewerUserId = r.ReviewerUserId,
                reviewerPersonRefId = r.ReviewerPersonRefId,
                reviewerName = r.ReviewerName,
                decision = r.Decision,
                isCustomAction = r.IsCustomAction,
                comment = r.Comment,
                actionedByUserId = r.ActionedByUserId,
                actionedByPersonRefId = r.ActionedByPersonRefId,
                reviewedAtUtc = r.ReviewedAtUtc,
            })
            .ToList();

        return JsonSerializer.Serialize(snapshot);
    }

    private static JsonDocument? ParseOptionalActionInput(string? actionInputJson, string actionName)
    {
        if (string.IsNullOrWhiteSpace(actionInputJson))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(actionInputJson);
        }
        catch (JsonException ex)
        {
            string message = $"Invalid JSON provided in action input for action '{actionName}'.";
            throw new CustomException(message, ex, [message], HttpStatusCode.BadRequest);
        }
    }

    private sealed record StageTally(
        int TotalCount,
        int ReviewedCount,
        int ApprovedCount,
        int RejectedCount,
        int ReturnedCount,
        List<ApprovalReview> PendingReviews);

    private sealed record StageEvaluationResult(
        bool StageCompleted,
        string? WinningOutcome,
        int ApprovedCount,
        int RejectedCount);

    private sealed record DocumentStatusSnapshot(
        ApprovalDocumentStatus Status,
        string? BusinessStatus);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to resume Elsa bookmark {BookmarkId} for DocumentRefId={DocumentRefId}, WorkflowInstanceId={WorkflowInstanceId} (Found={BookmarkFound}, Error={ErrorMessage}).")]
    private partial void LogBookmarkResumeFailed(string documentRefId, string workflowInstanceId, string bookmarkId, bool bookmarkFound, string? errorMessage);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stage {StageRefId} on DocumentRefId={DocumentRefId} completed with outcome '{Outcome}' but no Elsa BookmarkId was bound.")]
    private partial void LogMissingBookmarkOnStageCompletion(string documentRefId, string stageRefId, string outcome);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Best-effort workflow cancellation failed on withdrawal for WorkflowInstanceId={WorkflowInstanceId} (DocumentRefId={DocumentRefId}).")]
    private partial void LogCancelWorkflowWarning(string workflowInstanceId, string documentRefId, Exception ex);
}
