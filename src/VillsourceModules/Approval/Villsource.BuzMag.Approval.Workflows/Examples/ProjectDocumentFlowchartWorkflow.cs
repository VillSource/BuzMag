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

        SetStatus setPeerReviewStatus = new()
        {
            Status = new Input<string>("PeerReview"),
            StageName = new Input<string?>("Technical & Security Peer Review"),
        };

        DirectApprover resolveLeadPositions = new()
        {
            Kind = new Input<DirectApproverKind>(DirectApproverKind.Position),
            TargetIds = new Input<IReadOnlyList<string>>(["POS-TECH-LEAD", "POS-SEC-LEAD"]),
            IncludeActing = new Input<bool>(true),
            Result = new Output<IReadOnlyList<ApproverTargetDto>>(reviewers),
        };

        OrgUnitApprover mergeOrgUnitLeader = new()
        {
            Scope = new Input<OrgUnitApproverScope>(OrgUnitApproverScope.SubjectOrgUnit),
            Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
            IncludeDelegates = new Input<bool>(true),
            MergeWith = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => reviewers.Get(ctx)),
            Result = new Output<IReadOnlyList<ApproverTargetDto>>(reviewers),
        };

        ParallelReview parallelPeerReview = new()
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

        CompleteApproval completeApproved = new()
        {
            Outcome = new Input<string>("Approved"),
            Comment = new Input<string?>("Project document approved by peer review quorum."),
        };

        CompleteApproval completeReturned = new()
        {
            Outcome = new Input<string>("Returned"),
            Comment = new Input<string?>("Project document returned for revisions."),
        };

        CompleteApproval completeRejected = new()
        {
            Outcome = new Input<string>("Rejected"),
            Comment = new Input<string?>("Project document rejected during peer review."),
        };

        CompleteApproval completeNoApprover = new()
        {
            Outcome = new Input<string>("Cancelled"),
            Comment = new Input<string?>("No peer reviewers were resolved for this document."),
        };

        builder.Root = new Flowchart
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
}
