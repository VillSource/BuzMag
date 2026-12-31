using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Open Review",
    Description = "Non-blocking stage opener for StateMachine State.Entry; pairs with outbound WaitAction transition triggers."
)]
public sealed class OpenReview : CodeActivity<string>
{
    [Input(
        DisplayName = "Stage Name",
        Description = "Display name of the review stage opened upon entering this state.",
        UIHint = InputUIHints.SingleLine,
        Order = 1)]
    public Input<string> StageName { get; set; } = default!;

    [Input(
        DisplayName = "Instructions (Optional)",
        Description = "Guidance displayed to reviewers in the approval inbox.",
        UIHint = InputUIHints.MultiLine,
        Order = 2)]
    public Input<string?> Instructions { get; set; } = default!;

    [Input(
        DisplayName = "Mode",
        Description = "Stage review mode (Single, FirstResponder, ParallelAll, ParallelQuorum, ParallelPercent, ParallelCollectAll).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ApprovalStageMode.Single,
        Order = 3)]
    public Input<ApprovalStageMode> Mode { get; set; } = new(ApprovalStageMode.Single);

    [Input(
        DisplayName = "Threshold",
        Description = "Required approval count (for ParallelQuorum) or percentage 1-100 (for ParallelPercent).",
        DefaultValue = 1,
        Order = 4)]
    public Input<int> Threshold { get; set; } = new(1);

    [Input(
        DisplayName = "Approvers (Optional)",
        Description = "Resolved approvers for this stage. Defaults to the Anchor's Effective Manager when left unset.",
        Order = 5)]
    public Input<IReadOnlyList<ApproverTargetDto>?> Approvers { get; set; } = default!;

    [Input(
        DisplayName = "Allow Withdrawal",
        Description = "Whether the Initiator or Anchor can withdraw the request while this stage is active.",
        DefaultValue = true,
        Order = 6)]
    public Input<bool> AllowWithdrawal { get; set; } = new(true);

    [Input(
        DisplayName = "Due Hours (Optional)",
        Description = "Optional SLA window in hours before this stage is considered overdue.",
        Order = 7)]
    public Input<int?> DueHours { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string stageName = WorkflowJsonHelper.RequireNonEmpty(StageName.GetOrDefault(context), nameof(StageName));
        string? instructions = WorkflowJsonHelper.NormalizeOptional(Instructions.GetOrDefault(context));
        ApprovalStageMode mode = Mode.GetOrDefault(context);
        int threshold = Threshold.GetOrDefault(context);
        IReadOnlyList<ApproverTargetDto>? approvers = Approvers.GetOrDefault(context);
        bool allowWithdrawal = AllowWithdrawal.GetOrDefault(context);
        int? dueHours = DueHours.GetOrDefault(context);

        int effectiveThreshold = threshold <= 0 ? 1 : threshold;
        int requiredCount = mode == ApprovalStageMode.ParallelPercent
            ? 1
            : Math.Max(1, effectiveThreshold);
        decimal? requiredPercent = null;
        if (mode == ApprovalStageMode.ParallelPercent)
        {
            requiredPercent = threshold <= 0 ? 50m : threshold;
        }

        OpenApprovalStageRequest request = new(
            WorkflowInstanceId: context.WorkflowExecutionContext.Id,
            StageName: stageName,
            Instructions: instructions,
            Mode: mode,
            RequiredCount: requiredCount,
            RequiredPercent: requiredPercent,
            Approvers: approvers,
            Actions: null,
            ActionMetadataJson: null,
            ShortCircuitActions: null,
            AllowWithdrawal: allowWithdrawal,
            DueHours: dueHours,
            BookmarkId: null);

        OpenApprovalStageResult stageResult = await bridge
            .OpenStageAsync(request, context.CancellationToken)
            .ConfigureAwait(false);

        context.SetResult(stageResult.StageRefId);
    }
}
