using System.Text.Json.Nodes;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities.Flowchart.Attributes;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Activities.Internal;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Approval.Workflows.UIHandlers;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Parallel Review",
    Description = "Opens a concurrent multi-reviewer stage where all reviewers can comment and act simultaneously under a quorum rule."
)]
[FlowNode("Approve", "Reject", "Return", "NoApprover", "Done")]
public sealed class ParallelReview : Activity<string>
{
    private static readonly IReadOnlyList<string> DefaultActions =
    [
        ApprovalBuiltInActions.Approve,
        ApprovalBuiltInActions.Reject,
        ApprovalBuiltInActions.Return,
    ];

    private static readonly IReadOnlyList<string> DefaultShortCircuitActions =
    [
        ApprovalBuiltInActions.Reject,
        ApprovalBuiltInActions.Return,
    ];

    [Input(
        DisplayName = "Stage Name",
        Description = "Display name of this parallel review stage.",
        UIHint = InputUIHints.SingleLine,
        Order = 1)]
    public Input<string> StageName { get; set; } = default!;

    [Input(
        DisplayName = "Instructions (Optional)",
        Description = "Guidance displayed to all reviewers in the approval inbox.",
        UIHint = InputUIHints.MultiLine,
        Order = 2)]
    public Input<string?> Instructions { get; set; } = default!;

    [Input(
        DisplayName = "Approvers",
        Description = "List of reviewers who will evaluate this stage concurrently.",
        Order = 3)]
    public Input<IReadOnlyList<ApproverTargetDto>> Approvers { get; set; } = default!;

    [Input(
        DisplayName = "Rule",
        Description = "Quorum rule governing when the parallel review completes.",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(ParallelReviewRuleOptionsProvider),
        DefaultValue = ApprovalStageMode.ParallelAll,
        Order = 4)]
    public Input<ApprovalStageMode> Rule { get; set; } = new(ApprovalStageMode.ParallelAll);

    [Input(
        DisplayName = "Threshold",
        Description = "Approval count required for ParallelQuorum, or percentage (1-100) for ParallelPercent.",
        DefaultValue = 1,
        Order = 5)]
    public Input<decimal> Threshold { get; set; } = new(1m);

    [Input(
        DisplayName = "Short-Circuit Actions",
        Description = "Actions that immediately conclude the stage. Pass an empty list [] to collect feedback without short-circuiting.",
        Order = 6)]
    public Input<IReadOnlyList<string>?> ShortCircuitActions { get; set; } = new(DefaultShortCircuitActions);

    [Input(
        DisplayName = "Actions",
        Description = "Allowed action keys presented to reviewers.",
        Order = 7)]
    public Input<IReadOnlyList<string>> Actions { get; set; } = new(DefaultActions);

    [Input(
        DisplayName = "Action Metadata (JSON)",
        Description = "Optional JSON map overriding button labels, variants, comment requirements, or dynamic form fields.",
        UIHint = InputUIHints.JsonEditor,
        DefaultValue = "{}",
        Order = 8)]
    public Input<string?> ActionMetadata { get; set; } = new("{}");

    [Input(
        DisplayName = "Allow Withdrawal",
        Description = "Whether the document Initiator or Anchor can withdraw the request while this stage is active.",
        DefaultValue = true,
        Order = 9)]
    public Input<bool> AllowWithdrawal { get; set; } = new(true);

    [Input(
        DisplayName = "Due Hours (Optional)",
        Description = "Optional SLA window in hours before this stage is considered overdue.",
        Order = 10)]
    public Input<int?> DueHours { get; set; } = default!;

    [Output(Description = "Number of reviewers who submitted Approve.")]
    public Output<int> ApprovedCount { get; set; } = default!;

    [Output(Description = "Number of reviewers who submitted Reject.")]
    public Output<int> RejectedCount { get; set; } = default!;

    [Output(Description = "JSON array containing every reviewer's decision, comment, and custom input.")]
    public Output<JsonArray?> Reviews { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string stageName = WorkflowJsonHelper.RequireNonEmpty(StageName.GetOrDefault(context), nameof(StageName));
        string? instructions = WorkflowJsonHelper.NormalizeOptional(Instructions.GetOrDefault(context));
        IReadOnlyList<ApproverTargetDto>? approvers = Approvers.GetOrDefault(context);
        ApprovalStageMode rule = Rule.GetOrDefault(context);
        decimal threshold = Threshold.GetOrDefault(context);
        IReadOnlyList<string>? shortCircuitActions = ShortCircuitActions.GetOrDefault(context);
        IReadOnlyList<string>? actions = Actions.GetOrDefault(context);
        string? actionMetadata = WorkflowJsonHelper.NormalizeOptional(ActionMetadata.GetOrDefault(context));
        bool allowWithdrawal = AllowWithdrawal.GetOrDefault(context);
        int? dueHours = DueHours.GetOrDefault(context);

        decimal positiveThreshold = threshold <= 0m ? 1m : threshold;
        int requiredCount = rule == ApprovalStageMode.ParallelQuorum
            ? Math.Max(1, (int)Math.Ceiling(positiveThreshold))
            : 1;
        decimal? requiredPercent = null;
        if (rule == ApprovalStageMode.ParallelPercent)
        {
            requiredPercent = threshold <= 0m ? 50m : threshold;
        }

        Bookmark bookmark = context.CreateBookmark(new CreateBookmarkArgs
        {
            Callback = OnResumeAsync,
            AutoBurn = true,
        });

        OpenApprovalStageRequest request = new(
            WorkflowInstanceId: context.WorkflowExecutionContext.Id,
            StageName: stageName,
            Instructions: instructions,
            Mode: rule,
            RequiredCount: requiredCount,
            RequiredPercent: requiredPercent,
            Approvers: approvers,
            Actions: actions is { Count: > 0 } ? actions : DefaultActions,
            ActionMetadataJson: actionMetadata,
            ShortCircuitActions: shortCircuitActions,
            AllowWithdrawal: allowWithdrawal,
            DueHours: dueHours,
            BookmarkId: bookmark.Id);

        OpenApprovalStageResult stageResult = await bridge
            .OpenStageAsync(request, context.CancellationToken)
            .ConfigureAwait(false);

        if (!stageResult.HasApprovers)
        {
            context.ClearBookmarks();
            context.SetResult("NoApprover");
            await context.CompleteActivityWithOutcomesAsync("NoApprover", "Done").ConfigureAwait(false);
        }
    }

    private async ValueTask OnResumeAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        ApprovalResumeStimulus? stimulus = ApprovalActivityJsonHelper.GetResumeStimulus(context);
        string outcome = !string.IsNullOrWhiteSpace(stimulus?.OutcomeAction)
            ? stimulus.OutcomeAction
            : ApprovalBuiltInActions.Approve;

        context.SetResult(outcome);
        ApprovedCount.Set(context, stimulus?.ApprovedCount ?? 0);
        RejectedCount.Set(context, stimulus?.RejectedCount ?? 0);
        Reviews.Set(context, ApprovalActivityJsonHelper.TryParseJsonArray(stimulus?.AllReviewsJson));

        await context.CompleteActivityWithOutcomesAsync(outcome, "Done").ConfigureAwait(false);
    }
}
