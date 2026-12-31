using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Workflows.Activities;
using Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

namespace Villsource.BuzMag.Approval.Workflows.Examples;

/// <summary>
/// Read-only Flowchart reference template illustrating chained approver resolution (<see cref="DirectApprover"/>
/// merged into <see cref="OrgUnitApprover"/>) feeding a concurrent <see cref="ParallelReview"/> quorum stage
/// without short-circuiting so all reviewers can submit feedback simultaneously.
/// </summary>
public sealed class ProjectDocumentFlowchartWorkflow : WorkflowBase
{
    public const string WorkflowDefinitionId = "example-approval-flowchart";

    protected override void Build(IWorkflowBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.DefinitionId = WorkflowDefinitionId;
        builder.Name = "[Example · Flowchart] Project Document Parallel Peer Review";
        builder.Description = "Flowchart approval workflow that resolves technical/security lead positions merged with Org Unit leadership and runs a non-short-circuiting parallel quorum peer review.";
        builder.AsReadonly();

        Variable<IReadOnlyList<ApproverTargetDto>> reviewers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("reviewers", []);
        Variable<string> peerDecision = builder.WithVariable<string>("peerDecision", string.Empty);

        builder.Root = BuildFlowchart(reviewers, peerDecision);
    }

    private static Flowchart BuildFlowchart(
        Variable<IReadOnlyList<ApproverTargetDto>> reviewers,
        Variable<string> peerDecision)
    {
        SetStatus setPeerReviewStatus = new()
        {
            Status = new Input<string>("PeerReview"),
            StageName = new Input<string?>("Technical & Security Peer Review"),
        };

        DirectApprover resolveLeadPositions = CreateResolveLeadPositions(reviewers);
        OrgUnitApprover mergeOrgUnitLeader = CreateMergeOrgUnitLeader(reviewers);
        ParallelReview parallelPeerReview = CreateParallelPeerReview(reviewers, peerDecision);

        CompleteApproval completeApproved = CreateCompleteApproval("Approved", "Project document approved by peer review quorum.");
        CompleteApproval completeReturned = CreateCompleteApproval("Returned", "Project document returned for revisions.");
        CompleteApproval completeRejected = CreateCompleteApproval("Rejected", "Project document rejected during peer review.");
        CompleteApproval completeNoApprover = CreateCompleteApproval("Cancelled", "No peer reviewers were resolved for this document.");

        return new Flowchart
        {
            Start = setPeerReviewStatus,
            Activities =
            {
                setPeerReviewStatus,
                resolveLeadPositions,
                mergeOrgUnitLeader,
                parallelPeerReview,
                completeApproved,
                completeReturned,
                completeRejected,
                completeNoApprover,
            },
            Connections =
            {
                new Connection(setPeerReviewStatus, resolveLeadPositions),
                new Connection(resolveLeadPositions, mergeOrgUnitLeader),
                new Connection(mergeOrgUnitLeader, parallelPeerReview),
                new Connection(new Endpoint(parallelPeerReview, ApprovalBuiltInActions.Approve), new Endpoint(completeApproved)),
                new Connection(new Endpoint(parallelPeerReview, ApprovalBuiltInActions.Return), new Endpoint(completeReturned)),
                new Connection(new Endpoint(parallelPeerReview, ApprovalBuiltInActions.Reject), new Endpoint(completeRejected)),
                new Connection(new Endpoint(parallelPeerReview, "NoApprover"), new Endpoint(completeNoApprover)),
            },
        };
    }

    private static DirectApprover CreateResolveLeadPositions(
        Variable<IReadOnlyList<ApproverTargetDto>> reviewers)
    {
        return new DirectApprover
        {
            Kind = new Input<DirectApproverKind>(DirectApproverKind.Position),
            TargetIds = new Input<IReadOnlyList<string>>(["POS-TECH-LEAD", "POS-SEC-LEAD"]),
            IncludeActing = new Input<bool>(true),
            Result = new Output<IReadOnlyList<ApproverTargetDto>>(reviewers),
        };
    }

    private static OrgUnitApprover CreateMergeOrgUnitLeader(
        Variable<IReadOnlyList<ApproverTargetDto>> reviewers)
    {
        return new OrgUnitApprover
        {
            Scope = new Input<OrgUnitApproverScope>(OrgUnitApproverScope.SubjectOrgUnit),
            Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
            IncludeDelegates = new Input<bool>(true),
            MergeWith = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => reviewers.Get(ctx)),
            Result = new Output<IReadOnlyList<ApproverTargetDto>>(reviewers),
        };
    }

    private static ParallelReview CreateParallelPeerReview(
        Variable<IReadOnlyList<ApproverTargetDto>> reviewers,
        Variable<string> peerDecision)
    {
        return new ParallelReview
        {
            StageName = new Input<string>("Technical & Security Peer Review"),
            Instructions = new Input<string?>("All peer reviewers can review and comment concurrently; 2 approvals satisfy quorum."),
            Approvers = new Input<IReadOnlyList<ApproverTargetDto>>(ctx => reviewers.Get(ctx) ?? []),
            Rule = new Input<ApprovalStageMode>(ApprovalStageMode.ParallelQuorum),
            Threshold = new Input<decimal>(2m),
            ShortCircuitActions = new Input<IReadOnlyList<string>?>((IReadOnlyList<string>?)[]),
            DueHours = new Input<int?>(72),
            Result = new Output<string>(peerDecision),
        };
    }

    private static CompleteApproval CreateCompleteApproval(string outcome, string comment)
    {
        return new CompleteApproval
        {
            Outcome = new Input<string>(outcome),
            Comment = new Input<string?>(comment),
        };
    }
}
