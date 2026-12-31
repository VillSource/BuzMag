using System.Text.Json;
using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Xunit;

namespace Villsource.BuzMag.Approval.Tests.Domain;

public sealed class ApprovalSpecsTests
{
    [Fact]
    public void SubmitApprovalDocumentSpec_Create_Computes_OnBehalf_And_Validates()
    {
        using JsonDocument payload = JsonDocument.Parse("""{"days": 3}""");
        ApprovalSourceIdentity source = ApprovalSourceIdentity.Create("Leave", "Annual", "LV-1");
        ApprovalAnchor anchor = ApprovalAnchor.Create("P-1", "u-1", "Alice");
        ApprovalActor initiator = ApprovalActor.RequiredUser("u-2", "P-2", "Bob");
        ApprovalWorkflowRef workflow = ApprovalWorkflowRef.Create("wf-def", "wf-inst");

        SubmitApprovalDocumentSpec spec = SubmitApprovalDocumentSpec.Create(
            source,
            attemptNo: 1,
            title: "  Annual Leave Request  ",
            anchor,
            initiator,
            payload,
            workflow,
            DateTimeOffset.UtcNow);

        spec.Title.ShouldBe("Annual Leave Request");
        spec.IsOnBehalf.ShouldBeTrue();

        Should.Throw<ArgumentOutOfRangeException>(() => SubmitApprovalDocumentSpec.Create(
            source, 0, "Title", anchor, initiator, payload, workflow, DateTimeOffset.UtcNow));

        Should.Throw<ArgumentException>(() => SubmitApprovalDocumentSpec.Create(
            source, 1, "Title", anchor, ApprovalActor.System, payload, workflow, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void OpenApprovalStageSpec_Create_Rejects_NonArray_Json()
    {
        using JsonDocument notAnArray = JsonDocument.Parse("""{"action":"Approve"}""");
        StageQuorum quorum = StageQuorum.ForApprovers(ApprovalStageMode.Single, 1);

        Should.Throw<ArgumentException>(() => OpenApprovalStageSpec.Create(
            "Manager Review",
            quorum,
            shortCircuitActions: notAnArray));

        Should.Throw<ArgumentException>(() => OpenApprovalStageSpec.Create(
            "Manager Review",
            quorum,
            allowedActions: notAnArray));
    }

    [Fact]
    public void ReviewDecisionSpec_Create_Requires_Actor_UserId_And_Normalizes()
    {
        ReviewDecisionSpec spec = ReviewDecisionSpec.Create(
            decision: "  Approve  ",
            isCustomAction: false,
            actor: ApprovalActor.RequiredUser("u-rev", "P-REV", "Reviewer"),
            comment: "  Looks good  ",
            onBehalfOfPersonRefId: "  P-ORIG  ");

        spec.Decision.ShouldBe("Approve");
        spec.Comment.ShouldBe("Looks good");
        spec.OnBehalfOfPersonRefId.ShouldBe("P-ORIG");

        Should.Throw<ArgumentException>(() => ReviewDecisionSpec.Create(
            "Approve",
            isCustomAction: false,
            actor: ApprovalActor.System));
    }

    [Fact]
    public void ApprovalLogEntrySpec_Create_Defaults_Actor_To_System()
    {
        ApprovalLogEntrySpec spec = ApprovalLogEntrySpec.Create(
            ApprovalLogEventType.AutoDecision,
            DateTimeOffset.UtcNow,
            action: "  AutoApprove  ",
            comment: "   ");

        spec.Actor.ShouldBeSameAs(ApprovalActor.System);
        spec.Action.ShouldBe("AutoApprove");
        spec.Comment.ShouldBeNull();
    }
}
