using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.StateMachine.Activities;
using Elsa.Workflows.Activities.StateMachine.Models;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Workflows.Activities;
using Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

namespace Villsource.BuzMag.Approval.Workflows.Workflows;

/// <summary>
/// Simple State Machine approval workflow with four states: Evaluate, EffectiveManagerReview, Reject, and Approve.
/// </summary>
public sealed class SimpleApprovalStateMachineWorkflow : WorkflowBase
{
    public const string WorkflowDefinitionId = "simple-approval-statemachine";
    public const int WorkflowVersion = 2;

    private const string EvaluateState = "Evaluate";
    private const string EffectiveManagerReviewState = "EffectiveManagerReview";
    private const string ApproveState = "Approve";
    private const string RejectState = "Reject";

    protected override void Build(IWorkflowBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.DefinitionId = WorkflowDefinitionId;
        builder.Version = WorkflowVersion;
        builder.Name = "Simple Approval (State Machine)";
        builder.Description = "Simple state machine approval workflow that evaluates the request, resolves the Anchor's effective manager (falling back to the OU manager if none is found), routes for review, and completes as approved or rejected.";
        builder.AsReadonly();

        Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("managerApprovers", []);

        builder.Root = new StateMachine
        {
            InitialState = EvaluateState,
            States =
            [
                new StateMachineState
                {
                    Name = EvaluateState,
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SetStatus
                            {
                                Status = new Input<string>("Evaluating"),
                                StageName = new Input<string?>("Evaluate"),
                            },
                            new ManagerApprover
                            {
                                Kind = new Input<ManagerApproverKind>(ManagerApproverKind.EffectiveManager),
                                Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                                FallbackToOrgUnit = new Input<bool>(false),
                                IncludeDelegates = new Input<bool>(true),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(managerApprovers),
                            },
                            new If
                            {
                                Condition = new Input<bool>(ctx => managerApprovers.Get(ctx) is not { Count: > 0 }),
                                Then = new Sequence
                                {
                                    Activities =
                                    {
                                        new RecordLog
                                        {
                                            Action = new Input<string>("FallbackToOrgUnitManager"),
                                            Note = new Input<string>("No effective manager resolved; falling back to Anchor's Organization Unit manager."),
                                        },
                                        new OrgUnitApprover
                                        {
                                            Scope = new Input<OrgUnitApproverScope>(OrgUnitApproverScope.SubjectOrgUnit),
                                            Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                                            IncludeDelegates = new Input<bool>(true),
                                            Result = new Output<IReadOnlyList<ApproverTargetDto>>(managerApprovers),
                                        },
                                    },
                                },
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = EffectiveManagerReviewState,
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SetStatus
                            {
                                Status = new Input<string>(EffectiveManagerReviewState),
                                StageName = new Input<string?>("Effective Manager Review"),
                            },
                            new OpenReview
                            {
                                StageName = new Input<string>("Effective Manager Review"),
                                Instructions = new Input<string?>("Please review and approve or reject this request."),
                                Mode = new Input<ApprovalStageMode>(ApprovalStageMode.Single),
                                Approvers = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => managerApprovers.Get(ctx)),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = ApproveState,
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SendNotice
                            {
                                To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                                Title = new Input<string>("Approval Request Approved"),
                                Message = new Input<string>("Your approval request has been approved by the effective manager."),
                            },
                            new CompleteApproval
                            {
                                Outcome = new Input<string>("Approved"),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = RejectState,
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SendNotice
                            {
                                To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                                Title = new Input<string>("Approval Request Rejected"),
                                Message = new Input<string>("Your approval request has been rejected."),
                            },
                            new CompleteApproval
                            {
                                Outcome = new Input<string>("Rejected"),
                            },
                        },
                    },
                },
            ],
            Transitions =
            [
                new Transition
                {
                    Name = "RouteToEffectiveManagerReview",
                    DisplayName = "Route to Effective Manager Review",
                    From = EvaluateState,
                    To = EffectiveManagerReviewState,
                    Condition = new Input<bool>(ctx => managerApprovers.Get(ctx) is { Count: > 0 }),
                },
                new Transition
                {
                    Name = "NoEffectiveManager",
                    DisplayName = "No Manager Found",
                    From = EvaluateState,
                    To = RejectState,
                    Condition = new Input<bool>(ctx => managerApprovers.Get(ctx) is not { Count: > 0 }),
                    Action = new RecordLog
                    {
                        Action = new Input<string>("NoApprover"),
                        Note = new Input<string>("No effective manager or OU manager was resolved; request rejected."),
                    },
                },
                new Transition
                {
                    Name = "EffectiveManagerApproved",
                    DisplayName = "Approve",
                    From = EffectiveManagerReviewState,
                    To = ApproveState,
                    Trigger = new WaitAction
                    {
                        Action = new Input<string>(ApprovalBuiltInActions.Approve),
                    },
                },
                new Transition
                {
                    Name = "EffectiveManagerRejected",
                    DisplayName = "Reject",
                    From = EffectiveManagerReviewState,
                    To = RejectState,
                    Trigger = new WaitAction
                    {
                        Action = new Input<string>(ApprovalBuiltInActions.Reject),
                    },
                },
            ],
        };
    }
}
