using System.Globalization;
using System.Text.Json.Nodes;
using Elsa.Extensions;
using Elsa.Scheduling.Activities;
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

namespace Villsource.BuzMag.Approval.Workflows.Examples;

/// <summary>
/// Read-only State Machine reference template illustrating auto-approval thresholds,
/// <see cref="OpenReview"/> + <see cref="WaitAction"/> custom clarification loops,
/// competing 48-hour <see cref="Delay"/> escalation, and a multi-resolver <see cref="ParallelReview"/> committee.
/// </summary>
public sealed class PurchaseApprovalStateMachineWorkflow : WorkflowBase
{
    public const string WorkflowDefinitionId = "example-approval-statemachine";

    private const string AskClarificationMetadataJson =
        """
        {
          "label": "Ask Clarification",
          "variant": "warning",
          "icon": "help-circle",
          "order": 20,
          "requiresComment": true,
          "fields": [
            {
              "name": "topic",
              "label": "Clarification Topic",
              "type": "string",
              "required": true
            }
          ]
        }
        """;

    private const string SubmitClarificationMetadataJson =
        """
        {
          "label": "Submit Clarification",
          "variant": "primary",
          "icon": "send",
          "order": 10,
          "requiresComment": true,
          "fields": []
        }
        """;

    protected override void Build(IWorkflowBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.DefinitionId = WorkflowDefinitionId;
        builder.Name = "[Example · State Machine] Purchase Approval with Escalation & Parallel Committee";
        builder.Description = "State Machine approval workflow featuring auto-approval for low amounts, manager review with custom clarification loop, 48h SLA escalation, and a Finance Committee parallel quorum review.";
        builder.AsReadonly();

        Variable<object?> totalAmount = builder.WithVariable<object?>("totalAmount", 0m);
        Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("managerApprovers", []);
        Variable<IReadOnlyList<ApproverTargetDto>> fallbackApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("fallbackApprovers", []);
        Variable<IReadOnlyList<ApproverTargetDto>> clarificationTargets =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("clarificationTargets", []);
        Variable<IReadOnlyList<ApproverTargetDto>> committeeApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("committeeApprovers", []);
        Variable<string> committeeDecision = builder.WithVariable<string>("committeeDecision", string.Empty);
        Variable<JsonObject?> clarificationInput = builder.WithVariable<JsonObject?>("clarificationInput", null);

        builder.Root = new StateMachine
        {
            InitialState = "Evaluate",
            States =
            [
                new StateMachineState
                {
                    Name = "Evaluate",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new ReadPayload
                            {
                                Path = new Input<string>("totalAmount"),
                                ValueType = new Input<PayloadValueType>(PayloadValueType.Decimal),
                                DefaultValue = new Input<object?>(0m),
                                Result = new Output<object?>(totalAmount),
                            },
                            new SetStatus
                            {
                                Status = new Input<string>("Evaluating"),
                                StageName = new Input<string?>("Evaluate"),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = "AutoApproved",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new RecordLog
                            {
                                Action = new Input<string>("AutoApproved"),
                                Note = new Input<string>("Purchase request auto-approved because totalAmount <= 1,000 THB."),
                            },
                            new SendNotice
                            {
                                To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                                Title = new Input<string>("Purchase Request Auto-Approved"),
                                Message = new Input<string>("Your purchase request met the auto-approval threshold and has been approved."),
                            },
                            new CompleteApproval
                            {
                                Outcome = new Input<string>("Approved"),
                                Comment = new Input<string?>("Auto-approved within threshold."),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = "ManagerReview",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SetStatus
                            {
                                Status = new Input<string>("ManagerReview"),
                                StageName = new Input<string?>("Manager Review"),
                            },
                            new ManagerApprover
                            {
                                Kind = new Input<ManagerApproverKind>(ManagerApproverKind.EffectiveManager),
                                Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                                FallbackToOrgUnit = new Input<bool>(true),
                                IncludeDelegates = new Input<bool>(true),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(managerApprovers),
                            },
                            new OpenReview
                            {
                                StageName = new Input<string>("Manager Review"),
                                Instructions = new Input<string?>("Approve, reject, or request clarification from the requester."),
                                Mode = new Input<ApprovalStageMode>(ApprovalStageMode.Single),
                                Approvers = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => managerApprovers.Get(ctx)),
                                DueHours = new Input<int?>(48),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = "Clarification",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SetStatus
                            {
                                Status = new Input<string>("WaitingClarification"),
                                StageName = new Input<string?>("Clarification"),
                            },
                            new DocumentApprover
                            {
                                Role = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(clarificationTargets),
                            },
                            new OpenReview
                            {
                                StageName = new Input<string>("Clarification Required"),
                                Instructions = new Input<string?>("Please respond to the manager's clarification question."),
                                Mode = new Input<ApprovalStageMode>(ApprovalStageMode.Single),
                                Approvers = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => clarificationTargets.Get(ctx)),
                            },
                            new SendNotice
                            {
                                To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                                Title = new Input<string>("Clarification Requested"),
                                Message = new Input<string>("Your manager requested clarification before approving this purchase request."),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = "FinanceCommittee",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SetStatus
                            {
                                Status = new Input<string>("FinanceCommittee"),
                                StageName = new Input<string?>("Finance Committee"),
                            },
                            new DirectApprover
                            {
                                Kind = new Input<DirectApproverKind>(DirectApproverKind.Position),
                                TargetIds = new Input<IReadOnlyList<string>>(["POS-FINANCE-CTRL"]),
                                IncludeActing = new Input<bool>(true),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(committeeApprovers),
                            },
                            new OrgUnitApprover
                            {
                                Scope = new Input<OrgUnitApproverScope>(OrgUnitApproverScope.SpecificOrgUnit),
                                OrgUnitRefId = new Input<string?>("OU-FINANCE"),
                                MergeWith = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => committeeApprovers.Get(ctx)),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(committeeApprovers),
                            },
                            new AuthorityLimitApprover
                            {
                                Amount = new Input<decimal>(ctx => ToDecimal(totalAmount.Get(ctx))),
                                Currency = new Input<string>("THB"),
                                Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                                MergeWith = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => committeeApprovers.Get(ctx)),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(committeeApprovers),
                            },
                            new ParallelReview
                            {
                                StageName = new Input<string>("Finance Committee Review"),
                                Instructions = new Input<string?>("Concurrent committee review; quorum of 2 approvals is required."),
                                Approvers = new Input<IReadOnlyList<ApproverTargetDto>>(ctx => committeeApprovers.Get(ctx) ?? []),
                                Rule = new Input<ApprovalStageMode>(ApprovalStageMode.ParallelQuorum),
                                Threshold = new Input<decimal>(2m),
                                DueHours = new Input<int?>(72),
                                Result = new Output<string>(committeeDecision),
                            },
                        },
                    },
                },
                new StateMachineState
                {
                    Name = "Approved",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SendNotice
                            {
                                To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                                Title = new Input<string>("Purchase Request Approved"),
                                Message = new Input<string>("Your purchase request has been approved by the Finance Committee."),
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
                    Name = "Rejected",
                    Entry = new Sequence
                    {
                        Activities =
                        {
                            new SendNotice
                            {
                                To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                                Title = new Input<string>("Purchase Request Rejected"),
                                Message = new Input<string>("Your purchase request was rejected."),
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
                    Name = "AutoApproveLowAmount",
                    DisplayName = "Auto-Approve (<= 1,000)",
                    From = "Evaluate",
                    To = "AutoApproved",
                    Condition = new Input<bool>(ctx => ToDecimal(totalAmount.Get(ctx)) <= 1000m),
                },
                new Transition
                {
                    Name = "RouteToManager",
                    DisplayName = "Requires Manager Review (> 1,000)",
                    From = "Evaluate",
                    To = "ManagerReview",
                    Condition = new Input<bool>(ctx => ToDecimal(totalAmount.Get(ctx)) > 1000m),
                },
                new Transition
                {
                    Name = "ManagerApproved",
                    DisplayName = "Approve",
                    From = "ManagerReview",
                    To = "FinanceCommittee",
                    Trigger = new WaitAction
                    {
                        Action = new Input<string>(ApprovalBuiltInActions.Approve),
                    },
                },
                new Transition
                {
                    Name = "ManagerAskedClarification",
                    DisplayName = "Ask Clarification",
                    From = "ManagerReview",
                    To = "Clarification",
                    Trigger = new WaitAction
                    {
                        Action = new Input<string>("AskClarification"),
                        ActionMetadata = new Input<string?>(AskClarificationMetadataJson),
                        Result = new Output<JsonObject?>(clarificationInput),
                    },
                },
                new Transition
                {
                    Name = "ManagerRejected",
                    DisplayName = "Reject",
                    From = "ManagerReview",
                    To = "Rejected",
                    Trigger = new WaitAction
                    {
                        Action = new Input<string>(ApprovalBuiltInActions.Reject),
                    },
                },
                new Transition
                {
                    Name = "EscalateManagerSla",
                    DisplayName = "SLA Escalation (48h)",
                    From = "ManagerReview",
                    To = "ManagerReview",
                    Trigger = Delay.FromHours(48),
                    Action = new Sequence
                    {
                        Activities =
                        {
                            new OrgUnitApprover
                            {
                                Scope = new Input<OrgUnitApproverScope>(OrgUnitApproverScope.AncestorOrgUnit),
                                Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                                AncestorLevel = new Input<int>(1),
                                Result = new Output<IReadOnlyList<ApproverTargetDto>>(fallbackApprovers),
                            },
                            new EscalateReview
                            {
                                FallbackApprovers = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => fallbackApprovers.Get(ctx)),
                                Reason = new Input<string>("Manager review exceeded 48-hour SLA; escalated to ancestor Org Unit leadership."),
                            },
                            new RecordLog
                            {
                                Action = new Input<string>("SlaEscalated"),
                                Note = new Input<string>("Escalated pending Manager Review after 48 hours."),
                            },
                        },
                    },
                },
                new Transition
                {
                    Name = "ClarificationSubmitted",
                    DisplayName = "Submit Clarification",
                    From = "Clarification",
                    To = "ManagerReview",
                    Trigger = new WaitAction
                    {
                        Action = new Input<string>("SubmitClarification"),
                        ActionMetadata = new Input<string?>(SubmitClarificationMetadataJson),
                    },
                },
                new Transition
                {
                    Name = "CommitteeApproved",
                    DisplayName = "Committee Approved",
                    From = "FinanceCommittee",
                    To = "Approved",
                    Condition = new Input<bool>(ctx =>
                        string.Equals(committeeDecision.Get(ctx), ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase)),
                },
                new Transition
                {
                    Name = "CommitteeRejected",
                    DisplayName = "Committee Rejected",
                    From = "FinanceCommittee",
                    To = "Rejected",
                    Condition = new Input<bool>(ctx =>
                        !string.Equals(committeeDecision.Get(ctx), ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase)),
                },
            ],
        };
    }

    private static decimal ToDecimal(object? value)
    {
        return value switch
        {
            decimal d => d,
            int i => i,
            long l => l,
            double dbl => (decimal)dbl,
            string s when decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed) => parsed,
            _ => 0m,
        };
    }
}
