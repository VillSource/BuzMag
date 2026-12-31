using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Xunit;

namespace Villsource.BuzMag.Approval.Tests.Domain;

public sealed class ApprovalValueObjectsTests
{
    [Fact]
    public void ApprovalSourceIdentity_Create_Normalizes_And_Builds_CorrelationId()
    {
        ApprovalSourceIdentity identity = ApprovalSourceIdentity.Create(
            source: "  Leave  ",
            documentType: "  AnnualLeave  ",
            documentNo: "  LV-2026-001  ",
            sourceDocumentRefId: "  ref-123  ",
            sourceUrl: "   ");

        identity.Source.ShouldBe("Leave");
        identity.DocumentType.ShouldBe("AnnualLeave");
        identity.DocumentNo.ShouldBe("LV-2026-001");
        identity.SourceDocumentRefId.ShouldBe("ref-123");
        identity.SourceUrl.ShouldBeNull();
        identity.BuildCorrelationId(2).ShouldBe("leave:annualleave:LV-2026-001:2");
    }

    [Theory]
    [InlineData("", "Type", "DOC-1")]
    [InlineData("Leave", "  ", "DOC-1")]
    [InlineData("Leave", "Type", "")]
    public void ApprovalSourceIdentity_Create_Throws_When_Required_Field_Missing(
        string source,
        string docType,
        string docNo)
    {
        Should.Throw<ArgumentException>(() => ApprovalSourceIdentity.Create(source, docType, docNo));
    }

    [Fact]
    public void ApprovalSourceIdentity_Create_Throws_When_Exceeds_MaxLength()
    {
        string tooLong = new('x', 65);
        Should.Throw<ArgumentException>(() => ApprovalSourceIdentity.Create(tooLong, "Type", "DOC-1"));
    }

    [Fact]
    public void ApprovalSourceIdentity_BuildCorrelationId_Throws_When_AttemptNo_Not_Positive()
    {
        ApprovalSourceIdentity identity = ApprovalSourceIdentity.Create("Leave", "Annual", "LV-1");
        Should.Throw<ArgumentOutOfRangeException>(() => identity.BuildCorrelationId(0));
    }

    [Fact]
    public void ApprovalWorkflowRef_Create_Normalizes_And_Validates()
    {
        ApprovalWorkflowRef wf = ApprovalWorkflowRef.Create("  def-1  ", "  inst-1  ");

        wf.DefinitionId.ShouldBe("def-1");
        wf.InstanceId.ShouldBe("inst-1");
        Should.Throw<ArgumentException>(() => ApprovalWorkflowRef.Create(" ", "inst-1"));
    }

    [Fact]
    public void ApprovalActor_Factories_And_IsOnBehalfOf_Behave_As_Expected()
    {
        ApprovalAnchor anchor = ApprovalAnchor.Create("  P-100  ", "  u-100  ", "  Alice  ");

        ApprovalActor.Optional(" ", null, "  ").ShouldBeSameAs(ApprovalActor.System);
        ApprovalActor.System.HasUser.ShouldBeFalse();

        ApprovalActor selfByPerson = ApprovalActor.RequiredUser("u-999", "p-100", "Alice");
        selfByPerson.IsOnBehalfOf(anchor).ShouldBeFalse();

        ApprovalActor onBehalfByPerson = ApprovalActor.RequiredUser("u-200", "P-200", "Bob");
        onBehalfByPerson.IsOnBehalfOf(anchor).ShouldBeTrue();

        ApprovalActor onBehalfByUserFallback = ApprovalActor.RequiredUser("u-200", null, "Bob");
        onBehalfByUserFallback.IsOnBehalfOf(anchor).ShouldBeTrue();

        ApprovalActor selfByUserFallback = ApprovalActor.RequiredUser("U-100", null, "Alice");
        selfByUserFallback.IsOnBehalfOf(anchor).ShouldBeFalse();
    }

    [Fact]
    public void ReviewerAssignment_Create_Normalizes_And_Requires_Fields()
    {
        ReviewerAssignment assignment = ReviewerAssignment.Create(
            userId: "  u-mgr  ",
            displayName: "  Manager One  ",
            resolvedByRule: "  EffectiveManager  ",
            personRefId: "  P-MGR  ",
            delegatedFromPersonRefId: "   ",
            delegatedFromName: null);

        assignment.Reviewer.UserId.ShouldBe("u-mgr");
        assignment.Reviewer.Name.ShouldBe("Manager One");
        assignment.Reviewer.PersonRefId.ShouldBe("P-MGR");
        assignment.ResolvedByRule.ShouldBe("EffectiveManager");
        assignment.DelegatedFromPersonRefId.ShouldBeNull();

        Should.Throw<ArgumentException>(() => ReviewerAssignment.Create("u-mgr", " ", "Rule"));
        Should.Throw<ArgumentException>(() => ReviewerAssignment.Create("u-mgr", "Mgr", " "));
    }

    [Theory]
    [InlineData(ApprovalStageMode.Single, 3, 2, null, 1, null)]
    [InlineData(ApprovalStageMode.FirstResponder, 3, 2, null, 1, null)]
    [InlineData(ApprovalStageMode.ParallelAll, 3, 1, null, 3, null)]
    [InlineData(ApprovalStageMode.ParallelCollectAll, 4, 1, null, 4, null)]
    [InlineData(ApprovalStageMode.ParallelQuorum, 3, 2, null, 2, null)]
    [InlineData(ApprovalStageMode.ParallelQuorum, 3, 10, null, 3, null)]
    [InlineData(ApprovalStageMode.ParallelQuorum, 3, 0, null, 1, null)]
    [InlineData(ApprovalStageMode.ParallelPercent, 3, 0, 50, 2, 50)]
    [InlineData(ApprovalStageMode.ParallelPercent, 5, 0, null, 3, 50)]
    public void StageQuorum_ForApprovers_Resolves_Expected_Requirements(
        ApprovalStageMode mode,
        int approverCount,
        int requestedCount,
        int? requestedPercentInt,
        int expectedCount,
        int? expectedPercentInt)
    {
        decimal? requestedPercent = requestedPercentInt.HasValue ? requestedPercentInt.Value : null;
        decimal? expectedPercent = expectedPercentInt.HasValue ? expectedPercentInt.Value : null;

        StageQuorum quorum = StageQuorum.ForApprovers(mode, approverCount, requestedCount, requestedPercent);

        quorum.Mode.ShouldBe(mode);
        quorum.RequiredCount.ShouldBe(expectedCount);
        quorum.RequiredPercent.ShouldBe(expectedPercent);
    }

    [Fact]
    public void StageQuorum_Create_Validates_Bounds_And_DefaultShortCircuitActions()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => StageQuorum.Create(ApprovalStageMode.ParallelQuorum, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => StageQuorum.Create(ApprovalStageMode.ParallelPercent, 1, 101m));

        StageQuorum.ForApprovers(ApprovalStageMode.ParallelAll, 2)
            .DefaultShortCircuitActions.ShouldBe([ApprovalBuiltInActions.Reject, ApprovalBuiltInActions.Return]);

        StageQuorum.ForApprovers(ApprovalStageMode.ParallelCollectAll, 2)
            .DefaultShortCircuitActions.ShouldBeNull();
    }
}
