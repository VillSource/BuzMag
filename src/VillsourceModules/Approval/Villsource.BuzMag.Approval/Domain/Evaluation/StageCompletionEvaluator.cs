using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Evaluation;

internal static class StageCompletionEvaluator
{
    public static StageEvaluationOutcome Evaluate(
        ApprovalStage stage,
        IReadOnlyCollection<ApprovalReview> documentReviews,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        StageTally tally = TallyStageReviews(stage.Id, documentReviews);
        HashSet<string> shortCircuitActions = DomainJson.ParseStringSet(stage.ShortCircuitActions);

        return stage.Mode switch
        {
            ApprovalStageMode.Single or ApprovalStageMode.FirstResponder =>
                EvaluateSingleOrFirstResponder(tally, actionTaken, nowUtc),
            ApprovalStageMode.ParallelAll =>
                EvaluateParallelAll(tally, shortCircuitActions, actionTaken, nowUtc),
            ApprovalStageMode.ParallelQuorum or ApprovalStageMode.ParallelPercent =>
                EvaluateParallelQuorum(stage.ToQuorum(), tally, shortCircuitActions, actionTaken, nowUtc),
            ApprovalStageMode.ParallelCollectAll =>
                EvaluateParallelCollectAll(tally, actionTaken),
            _ =>
                EvaluateSingleOrFirstResponder(tally, actionTaken, nowUtc),
        };
    }

    private static StageTally TallyStageReviews(ApprovalStageId stageId, IReadOnlyCollection<ApprovalReview> documentReviews)
    {
        // Exclude Reassigned/Expired/Cancelled reviews from earlier escalations on the same stage.
        List<ApprovalReview> activeReviews = documentReviews
            .Where(r => r.ApprovalStageId == stageId &&
                        r.Status is ApprovalReviewStatus.Pending
                            or ApprovalReviewStatus.Reviewed
                            or ApprovalReviewStatus.Superseded)
            .ToList();

        List<ApprovalReview> reviewed = activeReviews
            .Where(r => r.Status == ApprovalReviewStatus.Reviewed)
            .ToList();

        List<ApprovalReview> pending = activeReviews
            .Where(r => r.Status == ApprovalReviewStatus.Pending)
            .ToList();

        int approvedCount = reviewed.Count(r => IsPositiveDecision(r.Decision));
        int rejectedCount = reviewed.Count(r => IsAction(r.Decision, ApprovalBuiltInActions.Reject));
        int returnedCount = reviewed.Count(r => IsAction(r.Decision, ApprovalBuiltInActions.Return));

        return new StageTally(
            TotalCount: activeReviews.Count,
            ReviewedCount: reviewed.Count,
            ApprovedCount: approvedCount,
            RejectedCount: rejectedCount,
            ReturnedCount: returnedCount,
            PendingReviews: pending);
    }

    private static StageEvaluationOutcome EvaluateSingleOrFirstResponder(
        StageTally tally,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        SupersedePending(tally.PendingReviews, nowUtc);
        return new StageEvaluationOutcome(true, actionTaken, tally.ApprovedCount, tally.RejectedCount);
    }

    private static StageEvaluationOutcome EvaluateParallelAll(
        StageTally tally,
        HashSet<string> shortCircuitActions,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        if (shortCircuitActions.Contains(actionTaken))
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            return new StageEvaluationOutcome(true, actionTaken, tally.ApprovedCount, tally.RejectedCount);
        }

        if (tally.PendingReviews.Count == 0)
        {
            string outcome = tally.ApprovedCount == tally.ReviewedCount
                ? ApprovalBuiltInActions.Approve
                : SelectMostSevereNonApproveOutcome(tally.RejectedCount, tally.ReturnedCount, actionTaken);
            return new StageEvaluationOutcome(true, outcome, tally.ApprovedCount, tally.RejectedCount);
        }

        return new StageEvaluationOutcome(false, null, tally.ApprovedCount, tally.RejectedCount);
    }

    private static StageEvaluationOutcome EvaluateParallelQuorum(
        StageQuorum quorum,
        StageTally tally,
        HashSet<string> shortCircuitActions,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        int requiredApprovals = quorum.ComputeRequiredApprovals(tally.TotalCount);

        if (shortCircuitActions.Contains(actionTaken))
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            return new StageEvaluationOutcome(true, actionTaken, tally.ApprovedCount, tally.RejectedCount);
        }

        if (tally.ApprovedCount >= requiredApprovals)
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            return new StageEvaluationOutcome(true, ApprovalBuiltInActions.Approve, tally.ApprovedCount, tally.RejectedCount);
        }

        // Quorum can no longer be reached mathematically — finish immediately to avoid deadlock.
        if (tally.ApprovedCount + tally.PendingReviews.Count < requiredApprovals)
        {
            SupersedePending(tally.PendingReviews, nowUtc);
            string failureOutcome = SelectMostSevereNonApproveOutcome(tally.RejectedCount, tally.ReturnedCount, actionTaken);
            return new StageEvaluationOutcome(true, failureOutcome, tally.ApprovedCount, tally.RejectedCount);
        }

        return new StageEvaluationOutcome(false, null, tally.ApprovedCount, tally.RejectedCount);
    }

    private static StageEvaluationOutcome EvaluateParallelCollectAll(
        StageTally tally,
        string actionTaken)
    {
        if (tally.PendingReviews.Count > 0)
        {
            return new StageEvaluationOutcome(false, null, tally.ApprovedCount, tally.RejectedCount);
        }

        string outcome = SelectCollectAllOutcome(tally, actionTaken);
        return new StageEvaluationOutcome(true, outcome, tally.ApprovedCount, tally.RejectedCount);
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
        IsAction(decision, ApprovalBuiltInActions.Approve) ||
        IsAction(decision, ApprovalBuiltInActions.Acknowledge);

    private static bool IsAction(string? decision, string expected) =>
        string.Equals(decision, expected, StringComparison.OrdinalIgnoreCase);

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

    private sealed record StageTally(
        int TotalCount,
        int ReviewedCount,
        int ApprovedCount,
        int RejectedCount,
        int ReturnedCount,
        List<ApprovalReview> PendingReviews);
}
