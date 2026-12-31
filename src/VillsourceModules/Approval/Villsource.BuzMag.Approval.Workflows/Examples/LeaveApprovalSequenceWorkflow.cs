using System.Globalization;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Workflows.Activities;
using Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

namespace Villsource.BuzMag.Approval.Workflows.Examples;

/// <summary>
/// Read-only Sequence reference template illustrating a two-step leave approval workflow that
/// dynamically adds a second senior/HR review step when requested leave duration exceeds 5 days.
/// </summary>
public sealed class LeaveApprovalSequenceWorkflow : WorkflowBase
{
    public const string WorkflowDefinitionId = "example-approval-sequence";

    protected override void Build(IWorkflowBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.DefinitionId = WorkflowDefinitionId;
        builder.Name = "[Example · Sequence] Two-Step Leave Approval";
        builder.Description = "Sequential leave approval workflow with direct manager review followed by conditional senior/HR review for leave requests exceeding 5 days.";
        builder.AsReadonly();

        Variable<object?> leaveDays = builder.WithVariable<object?>("leaveDays", 0m);
        Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("managerApprovers", []);
        Variable<IReadOnlyList<ApproverTargetDto>> secondStepApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("secondStepApprovers", []);
        Variable<string> decision = builder.WithVariable<string>("decision", string.Empty);

        builder.Root = new Sequence
        {
            Activities =
            {
                new ReadPayload
                {
                    Path = new Input<string>("leave.totalUnits"),
                    ValueType = new Input<PayloadValueType>(PayloadValueType.Decimal),
                    DefaultValue = new Input<object?>(0m),
                    Result = new Output<object?>(leaveDays),
                },
                new SetStatus
                {
                    Status = new Input<string>("PendingManagerApproval"),
                    StageName = new Input<string?>("Manager Approval"),
                },
                CreateManagerReviewResolver(managerApprovers),
                CreateManagerReviewAwait(managerApprovers, decision),
                CreateExtendedLeaveIf(leaveDays, secondStepApprovers, decision),
                new SendNotice
                {
                    To = new Input<NoticeRecipientKind>(NoticeRecipientKind.Both),
                    Title = new Input<string>("Leave Approval Completed"),
                    Message = new Input<string>(ctx => $"Your leave request finished with decision: {decision.Get(ctx)}."),
                },
                new CompleteApproval
                {
                    Outcome = new Input<string>(ctx => decision.Get(ctx) ?? "Approved"),
                },
            },
        };
    }

    private static ManagerApprover CreateManagerReviewResolver(
        Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers)
    {
        return new ManagerApprover
        {
            Kind = new Input<ManagerApproverKind>(ManagerApproverKind.EffectiveManager),
            Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
            FallbackToOrgUnit = new Input<bool>(true),
            IncludeDelegates = new Input<bool>(true),
            Result = new Output<IReadOnlyList<ApproverTargetDto>>(managerApprovers),
        };
    }

    private static AwaitReview CreateManagerReviewAwait(
        Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers,
        Variable<string> decision)
    {
        return new AwaitReview
        {
            StageName = new Input<string>("Manager Approval"),
            Instructions = new Input<string?>("Review the employee's leave request dates and team coverage."),
            Mode = new Input<ApprovalStageMode>(ApprovalStageMode.Single),
            Approvers = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => managerApprovers.Get(ctx)),
            DueHours = new Input<int?>(24),
            Result = new Output<string>(decision),
        };
    }

    private static If CreateExtendedLeaveIf(
        Variable<object?> leaveDays,
        Variable<IReadOnlyList<ApproverTargetDto>> secondStepApprovers,
        Variable<string> decision)
    {
        return new If
        {
            Condition = new Input<bool>(ctx =>
                string.Equals(decision.Get(ctx), ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase) &&
                ToDecimal(leaveDays.Get(ctx)) > 5m),
            Then = new Sequence
            {
                Activities =
                {
                    new SetStatus
                    {
                        Status = new Input<string>("PendingExtendedLeaveApproval"),
                        StageName = new Input<string?>("Extended Leave Review"),
                    },
                    new ReportingChainApprover
                    {
                        Mode = new Input<ReportingChainMode>(ReportingChainMode.MinJobGrade),
                        Subject = new Input<ApprovalSubjectKind>(ApprovalSubjectKind.Anchor),
                        MinRankOrder = new Input<int?>(5),
                        MaxDepth = new Input<int>(5),
                        IncludeDelegates = new Input<bool>(true),
                        Result = new Output<IReadOnlyList<ApproverTargetDto>>(secondStepApprovers),
                    },
                    new OrgUnitApprover
                    {
                        Scope = new Input<OrgUnitApproverScope>(OrgUnitApproverScope.SpecificOrgUnit),
                        OrgUnitRefId = new Input<string?>("OU-HR"),
                        IncludeDelegates = new Input<bool>(true),
                        MergeWith = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => secondStepApprovers.Get(ctx)),
                        Result = new Output<IReadOnlyList<ApproverTargetDto>>(secondStepApprovers),
                    },
                    new AwaitReview
                    {
                        StageName = new Input<string>("Extended Leave Review"),
                        Instructions = new Input<string?>("Second-level approval required because leave exceeds 5 days."),
                        Mode = new Input<ApprovalStageMode>(ApprovalStageMode.FirstResponder),
                        Approvers = new Input<IReadOnlyList<ApproverTargetDto>?>(ctx => secondStepApprovers.Get(ctx)),
                        DueHours = new Input<int?>(48),
                        Result = new Output<string>(decision),
                    },
                },
            },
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
