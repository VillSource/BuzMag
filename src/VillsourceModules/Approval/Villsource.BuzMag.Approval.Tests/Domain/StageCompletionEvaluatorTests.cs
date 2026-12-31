using System.Text.Json;
using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Evaluation;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Xunit;

namespace Villsource.BuzMag.Approval.Tests.Domain;

public sealed class StageCompletionEvaluatorTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FirstResponder_Completes_Immediately_And_Supersedes_Other_Pending_Reviews()
    {
        (ApprovalDocument doc, ApprovalStage stage, List<ApprovalReview> reviews) = CreateStageWithReviewers(
            ApprovalStageMode.FirstResponder,
            reviewerCount: 2);

        StageEvaluationOutcome outcome = RecordDecision(doc, stage, reviews[0], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(5));

        outcome.StageCompleted.ShouldBeTrue();
        outcome.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Approve);
        stage.Status.ShouldBe(ApprovalStageStatus.Completed);
        reviews[1].Status.ShouldBe(ApprovalReviewStatus.Superseded);
    }

    [Fact]
    public void ParallelAll_Waits_For_All_Approvals_And_ShortCircuits_On_Reject()
    {
        (ApprovalDocument doc, ApprovalStage stage, List<ApprovalReview> reviews) = CreateStageWithReviewers(
            ApprovalStageMode.ParallelAll,
            reviewerCount: 2,
            shortCircuitJson: """["Reject","Return"]""");

        StageEvaluationOutcome first = RecordDecision(doc, stage, reviews[0], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(2));
        first.StageCompleted.ShouldBeFalse();
        stage.Status.ShouldBe(ApprovalStageStatus.Pending);

        StageEvaluationOutcome second = RecordDecision(doc, stage, reviews[1], ApprovalBuiltInActions.Reject, BaseTime.AddMinutes(3));
        second.StageCompleted.ShouldBeTrue();
        second.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Reject);
        stage.Status.ShouldBe(ApprovalStageStatus.Completed);
    }

    [Fact]
    public void ParallelQuorum_Completes_On_Threshold_And_Detects_Deadlock()
    {
        (ApprovalDocument approveDoc, ApprovalStage approveStage, List<ApprovalReview> approveReviews) = CreateStageWithReviewers(
            ApprovalStageMode.ParallelQuorum,
            reviewerCount: 3,
            requestedCount: 2);

        RecordDecision(approveDoc, approveStage, approveReviews[0], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(1))
            .StageCompleted.ShouldBeFalse();

        StageEvaluationOutcome quorumMet = RecordDecision(approveDoc, approveStage, approveReviews[1], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(2));
        quorumMet.StageCompleted.ShouldBeTrue();
        quorumMet.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Approve);
        approveReviews[2].Status.ShouldBe(ApprovalReviewStatus.Superseded);

        (ApprovalDocument deadlockDoc, ApprovalStage deadlockStage, List<ApprovalReview> deadlockReviews) = CreateStageWithReviewers(
            ApprovalStageMode.ParallelQuorum,
            reviewerCount: 3,
            requestedCount: 2);

        RecordDecision(deadlockDoc, deadlockStage, deadlockReviews[0], ApprovalBuiltInActions.Reject, BaseTime.AddMinutes(1))
            .StageCompleted.ShouldBeFalse();

        StageEvaluationOutcome deadlock = RecordDecision(deadlockDoc, deadlockStage, deadlockReviews[1], ApprovalBuiltInActions.Return, BaseTime.AddMinutes(2));
        deadlock.StageCompleted.ShouldBeTrue();
        deadlock.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Reject);
        deadlockReviews[2].Status.ShouldBe(ApprovalReviewStatus.Superseded);
    }

    [Fact]
    public void ParallelPercent_Uses_Ceiling_Threshold()
    {
        (ApprovalDocument doc, ApprovalStage stage, List<ApprovalReview> reviews) = CreateStageWithReviewers(
            ApprovalStageMode.ParallelPercent,
            reviewerCount: 3,
            requestedPercent: 50m);

        RecordDecision(doc, stage, reviews[0], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(1))
            .StageCompleted.ShouldBeFalse();

        StageEvaluationOutcome second = RecordDecision(doc, stage, reviews[1], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(2));
        second.StageCompleted.ShouldBeTrue();
        second.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Approve);
        reviews[2].Status.ShouldBe(ApprovalReviewStatus.Superseded);
    }

    [Fact]
    public void ParallelCollectAll_Waits_For_All_Reviewers_Before_Selecting_Outcome()
    {
        (ApprovalDocument doc, ApprovalStage stage, List<ApprovalReview> reviews) = CreateStageWithReviewers(
            ApprovalStageMode.ParallelCollectAll,
            reviewerCount: 3);

        RecordDecision(doc, stage, reviews[0], ApprovalBuiltInActions.Reject, BaseTime.AddMinutes(1))
            .StageCompleted.ShouldBeFalse();
        RecordDecision(doc, stage, reviews[1], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(2))
            .StageCompleted.ShouldBeFalse();

        StageEvaluationOutcome finalOutcome = RecordDecision(doc, stage, reviews[2], ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(3));
        finalOutcome.StageCompleted.ShouldBeTrue();
        finalOutcome.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Approve);
        finalOutcome.ApprovedCount.ShouldBe(2);
        finalOutcome.RejectedCount.ShouldBe(1);
    }

    [Fact]
    public void RecordReviewDecision_Ignores_Reassigned_Reviews_After_Escalation()
    {
        (ApprovalDocument doc, ApprovalStage stage, List<ApprovalReview> reviews) = CreateStageWithReviewers(
            ApprovalStageMode.ParallelAll,
            reviewerCount: 1);

        ReviewerAssignment fallback = ReviewerAssignment.Create("u-fallback", "Fallback", "Escalation");
        doc.EscalateActiveStage([fallback], "Escalated", BaseTime.AddMinutes(2));

        ApprovalReview fallbackReview = doc.Reviews.Single(r => r.ReviewerUserId == "u-fallback");
        StageEvaluationOutcome outcome = RecordDecision(doc, stage, fallbackReview, ApprovalBuiltInActions.Approve, BaseTime.AddMinutes(5));

        reviews[0].Status.ShouldBe(ApprovalReviewStatus.Reassigned);
        outcome.StageCompleted.ShouldBeTrue();
        outcome.WinningOutcome.ShouldBe(ApprovalBuiltInActions.Approve);
    }

    private static (ApprovalDocument Document, ApprovalStage Stage, List<ApprovalReview> Reviews) CreateStageWithReviewers(
        ApprovalStageMode mode,
        int reviewerCount,
        int requestedCount = 1,
        decimal? requestedPercent = null,
        string? shortCircuitJson = null)
    {
        ApprovalDocument doc = ApprovalDocumentLifecycleTests.CreateSubmittedDocument();
        using JsonDocument? shortCircuit = shortCircuitJson is null ? null : JsonDocument.Parse(shortCircuitJson);

        StageQuorum quorum = StageQuorum.ForApprovers(mode, reviewerCount, requestedCount, requestedPercent);
        OpenApprovalStageSpec stageSpec = OpenApprovalStageSpec.Create(
            "Review Stage",
            quorum,
            shortCircuitActions: shortCircuit);

        ApprovalStage stage = doc.OpenStage(stageSpec, BaseTime);
        var reviews = new List<ApprovalReview>(reviewerCount);

        for (int i = 1; i <= reviewerCount; i++)
        {
            ReviewerAssignment assignment = ReviewerAssignment.Create($"u-rev-{i}", $"Reviewer {i}", "Direct");
            reviews.Add(doc.AssignReviewer(stage, assignment, null, BaseTime));
        }

        return (doc, stage, reviews);
    }

    private static StageEvaluationOutcome RecordDecision(
        ApprovalDocument doc,
        ApprovalStage stage,
        ApprovalReview review,
        string action,
        DateTimeOffset nowUtc)
    {
        ReviewDecisionSpec decision = ReviewDecisionSpec.Create(
            decision: action,
            isCustomAction: false,
            actor: ApprovalActor.RequiredUser(review.ReviewerUserId, review.ReviewerPersonRefId, review.ReviewerName));

        return doc.RecordReviewDecision(stage, review, decision, nowUtc);
    }
}
