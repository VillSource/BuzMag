using System.Text.Json;
using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Events;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Xunit;

namespace Villsource.BuzMag.Approval.Tests.Domain;

public sealed class ApprovalDocumentLifecycleTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Submit_Initializes_Document_Clones_Payload_Logs_And_Raises_Event()
    {
        ApprovalDocument doc = CreateSubmittedDocument();

        doc.Status.ShouldBe(ApprovalDocumentStatus.Submitted);
        doc.IsTerminal.ShouldBeFalse();
        doc.Source.ShouldBe("Leave");
        doc.DocumentType.ShouldBe("Annual");
        doc.DocumentNo.ShouldBe("LV-001");
        doc.Payload.RootElement.GetProperty("days").GetInt32().ShouldBe(2);
        doc.Logs.Count.ShouldBe(1);
        doc.Logs.First().SequenceNo.ShouldBe(1);
        doc.Logs.First().EventType.ShouldBe(ApprovalLogEventType.Submitted);
        doc.DomainEvents.OfType<ApprovalDocumentSubmittedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void OpenStage_Cancels_Previous_Pending_Stage_And_Reviews_Automatically()
    {
        ApprovalDocument doc = CreateSubmittedDocument();
        ApprovalStage firstStage = OpenSingleStage(doc, "Stage 1", BaseTime.AddMinutes(1));
        ApprovalReview firstReview = doc.AssignReviewer(
            firstStage,
            ReviewerAssignment.Create("u-mgr1", "Manager 1", "Manager"),
            dueAtUtc: null,
            BaseTime.AddMinutes(1));

        ApprovalStage secondStage = OpenSingleStage(doc, "Stage 2", BaseTime.AddMinutes(5));

        firstStage.Status.ShouldBe(ApprovalStageStatus.Cancelled);
        firstReview.Status.ShouldBe(ApprovalReviewStatus.Cancelled);
        secondStage.StageOrder.ShouldBe(2);
        secondStage.Status.ShouldBe(ApprovalStageStatus.Pending);
        doc.CurrentStageName.ShouldBe("Stage 2");
        doc.GetActivePendingStage().ShouldBeSameAs(secondStage);
    }

    [Fact]
    public void EscalateActiveStage_Reassigns_Pending_Reviews_And_Assigns_Fallbacks()
    {
        ApprovalDocument doc = CreateSubmittedDocument();
        ApprovalStage stage = OpenSingleStage(doc, "Manager Approval", BaseTime.AddMinutes(1));
        ApprovalReview originalReview = doc.AssignReviewer(
            stage,
            ReviewerAssignment.Create("u-mgr1", "Manager 1", "Manager"),
            dueAtUtc: BaseTime.AddHours(24),
            BaseTime.AddMinutes(1));

        ReviewerAssignment fallback = ReviewerAssignment.Create("u-dir", "Director", "Escalation");
        ApprovalStage? escalated = doc.EscalateActiveStage([fallback], "SLA breached", BaseTime.AddHours(25));

        escalated.ShouldBeSameAs(stage);
        originalReview.Status.ShouldBe(ApprovalReviewStatus.Reassigned);
        doc.Reviews.Count.ShouldBe(2);
        doc.Reviews.Last().ReviewerUserId.ShouldBe("u-dir");
        doc.Reviews.Last().Status.ShouldBe(ApprovalReviewStatus.Pending);
        doc.Logs.Last().EventType.ShouldBe(ApprovalLogEventType.Escalated);
        doc.Logs.Last().Comment.ShouldBe("SLA breached");
    }

    [Fact]
    public void SetBusinessStatus_Updates_Status_And_Raises_Event_Only_When_Requested()
    {
        ApprovalDocument doc = CreateSubmittedDocument();
        doc.ClearDomainEvents();

        doc.SetBusinessStatus("PendingHR", "HR Verification", ApprovalActor.System, null, notifySource: false, BaseTime.AddMinutes(2));
        doc.BusinessStatus.ShouldBe("PendingHR");
        doc.CurrentStageName.ShouldBe("HR Verification");
        doc.DomainEvents.ShouldBeEmpty();

        doc.SetBusinessStatus("ApprovedByHR", null, ApprovalActor.RequiredUser("u-hr"), "Checked", notifySource: true, BaseTime.AddMinutes(3));
        doc.BusinessStatus.ShouldBe("ApprovedByHR");
        doc.CurrentStageName.ShouldBe("HR Verification");
        doc.DomainEvents.OfType<ApprovalStatusChangedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void Complete_Cancels_Open_Work_Sets_Final_Fields_And_Is_Idempotent()
    {
        ApprovalDocument doc = CreateSubmittedDocument();
        ApprovalStage stage = OpenSingleStage(doc, "Manager Approval", BaseTime.AddMinutes(1));
        ApprovalReview review = doc.AssignReviewer(
            stage,
            ReviewerAssignment.Create("u-mgr", "Manager", "Manager"),
            null,
            BaseTime.AddMinutes(1));
        doc.ClearDomainEvents();

        using JsonDocument resultPayload = JsonDocument.Parse("""{"approvedAmount": 500}""");
        ApprovalActor actor = ApprovalActor.RequiredUser("u-mgr", "P-MGR", "Manager");

        doc.Complete("Approve", ApprovalDocumentStatus.Approved, actor, "Done", resultPayload, BaseTime.AddMinutes(10));
        doc.Complete("Reject", ApprovalDocumentStatus.Rejected, actor, "Ignored", null, BaseTime.AddMinutes(11));

        doc.Status.ShouldBe(ApprovalDocumentStatus.Approved);
        doc.IsTerminal.ShouldBeTrue();
        doc.FinalOutcome.ShouldBe("Approve");
        doc.FinalActorUserId.ShouldBe("u-mgr");
        doc.CurrentStageName.ShouldBeNull();
        stage.Status.ShouldBe(ApprovalStageStatus.Cancelled);
        review.Status.ShouldBe(ApprovalReviewStatus.Cancelled);
        doc.DomainEvents.OfType<ApprovalDocumentCompletedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void Withdraw_And_Participant_Predicates_Enforce_Invariants()
    {
        ApprovalDocument doc = CreateSubmittedDocument();
        ApprovalStage lockedStage = OpenSingleStage(doc, "Locked Stage", BaseTime.AddMinutes(1), allowWithdrawal: false);
        doc.AssignReviewer(lockedStage, ReviewerAssignment.Create("u-rev", "Reviewer", "Direct"), null, BaseTime.AddMinutes(1));

        doc.IsSubmitterOrSubject("u-init").ShouldBeTrue();
        doc.IsSubmitterOrSubject("u-anchor").ShouldBeTrue();
        doc.IsSubmitterOrSubject("u-other").ShouldBeFalse();
        doc.IsParticipant("u-rev").ShouldBeTrue();
        doc.CanWithdraw("u-init").ShouldBeFalse();

        doc.Withdraw(ApprovalActor.RequiredUser("u-init", "P-INIT", "Initiator"), "No longer needed", BaseTime.AddMinutes(5));
        doc.Status.ShouldBe(ApprovalDocumentStatus.Withdrawn);

        Should.Throw<InvalidOperationException>(() =>
            doc.Withdraw(ApprovalActor.RequiredUser("u-init"), "Twice", BaseTime.AddMinutes(6)));
    }

    [Fact]
    public void Cancel_MarkFaulted_And_RequestNotice_Produce_Expected_Events()
    {
        ApprovalDocument cancelledDoc = CreateSubmittedDocument();
        cancelledDoc.ClearDomainEvents();
        cancelledDoc.Cancel(ApprovalActor.System, "Source deleted", BaseTime.AddMinutes(2));
        cancelledDoc.Status.ShouldBe(ApprovalDocumentStatus.Cancelled);
        cancelledDoc.DomainEvents.OfType<ApprovalDocumentCompletedDomainEvent>().Count().ShouldBe(1);

        ApprovalDocument faultedDoc = CreateSubmittedDocument();
        faultedDoc.ClearDomainEvents();
        faultedDoc.RequestNotice("u-anchor", "Reminder", "Please review");
        faultedDoc.MarkFaulted("Engine error", BaseTime.AddMinutes(2));
        faultedDoc.Status.ShouldBe(ApprovalDocumentStatus.Faulted);
        faultedDoc.DomainEvents.OfType<ApprovalNoticeRequestedDomainEvent>().Count().ShouldBe(1);
        faultedDoc.DomainEvents.OfType<ApprovalDocumentCompletedDomainEvent>().Count().ShouldBe(1);
    }

    internal static ApprovalDocument CreateSubmittedDocument()
    {
        using JsonDocument payload = JsonDocument.Parse("""{"days": 2}""");
        SubmitApprovalDocumentSpec spec = SubmitApprovalDocumentSpec.Create(
            source: ApprovalSourceIdentity.Create("Leave", "Annual", "LV-001"),
            attemptNo: 1,
            title: "Leave Request",
            anchor: ApprovalAnchor.Create("P-ANCHOR", "u-anchor", "Anchor User"),
            initiator: ApprovalActor.RequiredUser("u-init", "P-INIT", "Initiator User"),
            payload: payload,
            workflow: ApprovalWorkflowRef.Create("leave-approval", "inst-001"),
            submittedAtUtc: BaseTime);

        return ApprovalDocument.Submit(spec);
    }

    private static ApprovalStage OpenSingleStage(
        ApprovalDocument document,
        string stageName,
        DateTimeOffset nowUtc,
        bool allowWithdrawal = true)
    {
        OpenApprovalStageSpec spec = OpenApprovalStageSpec.Create(
            stageName,
            StageQuorum.ForApprovers(ApprovalStageMode.Single, 1),
            allowWithdrawal: allowWithdrawal);

        return document.OpenStage(spec, nowUtc);
    }
}
