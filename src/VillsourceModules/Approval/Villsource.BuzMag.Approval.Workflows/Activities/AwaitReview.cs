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
    DisplayName = "Await Review",
    Description = "Opens a sequential or first-responder review stage and suspends the workflow until a reviewer submits an action."
)]
[FlowNode("Approve", "Reject", "Return", "NoApprover", "Done")]
public sealed class AwaitReview : Activity<string>
{
    private static readonly IReadOnlyList<string> DefaultActions =
    [
        ApprovalBuiltInActions.Approve,
        ApprovalBuiltInActions.Reject,
        ApprovalBuiltInActions.Return,
    ];

    [Input(
        DisplayName = "Stage Name",
        Description = "Display name of this approval review stage.",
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
        Description = "Single assigns one primary reviewer; FirstResponder lets any reviewer in a pool decide first.",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(AwaitReviewModeOptionsProvider),
        DefaultValue = ApprovalStageMode.Single,
        Order = 3)]
    public Input<ApprovalStageMode> Mode { get; set; } = new(ApprovalStageMode.Single);

    [Input(
        DisplayName = "Approvers (Optional)",
        Description = "Resolved approvers for this stage. When left unset, defaults to the Anchor's Effective Manager.",
        Order = 4)]
    public Input<IReadOnlyList<ApproverTargetDto>?> Approvers { get; set; } = default!;

    [Input(
        DisplayName = "Actions",
        Description = "Allowed action keys presented to reviewers (e.g., Approve, Reject, Return, or custom keys).",
        Order = 5)]
    public Input<IReadOnlyList<string>> Actions { get; set; } = new(DefaultActions);

    [Input(
        DisplayName = "Action Metadata (JSON)",
        Description = "Optional JSON map overriding button labels, variants, comment requirements, or dynamic form fields.",
        UIHint = InputUIHints.JsonEditor,
        DefaultValue = "{}",
        Order = 6)]
    public Input<string?> ActionMetadata { get; set; } = new("{}");

    [Input(
        DisplayName = "Allow Withdrawal",
        Description = "Whether the document Initiator or Anchor can withdraw the request while this stage is active.",
        DefaultValue = true,
        Order = 7)]
    public Input<bool> AllowWithdrawal { get; set; } = new(true);

    [Input(
        DisplayName = "Due Hours (Optional)",
        Description = "Optional SLA window in hours before this stage is considered overdue.",
        Order = 8)]
    public Input<int?> DueHours { get; set; } = default!;

    [Output(Description = "Identity UserId of the reviewer who submitted the winning action.")]
    public Output<string?> ActorUserId { get; set; } = default!;

    [Output(Description = "Person ReferenceId of the reviewer who submitted the winning action, when linked.")]
    public Output<string?> ActorPersonRefId { get; set; } = default!;

    [Output(Description = "Comment entered by the reviewer when submitting the action.")]
    public Output<string?> Comment { get; set; } = default!;

    [Output(Description = "Structured JSON object captured from any dynamic action form fields.")]
    public Output<JsonObject?> ActionInput { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string stageName = WorkflowJsonHelper.RequireNonEmpty(StageName.GetOrDefault(context), nameof(StageName));
        string? instructions = WorkflowJsonHelper.NormalizeOptional(Instructions.GetOrDefault(context));
        ApprovalStageMode mode = Mode.GetOrDefault(context);
        IReadOnlyList<ApproverTargetDto>? approvers = Approvers.GetOrDefault(context);
        IReadOnlyList<string>? actions = Actions.GetOrDefault(context);
        string? actionMetadata = WorkflowJsonHelper.NormalizeOptional(ActionMetadata.GetOrDefault(context));
        bool allowWithdrawal = AllowWithdrawal.GetOrDefault(context);
        int? dueHours = DueHours.GetOrDefault(context);

        Bookmark bookmark = context.CreateBookmark(new CreateBookmarkArgs
        {
            Callback = OnResumeAsync,
            AutoBurn = true,
        });

        OpenApprovalStageRequest request = new(
            WorkflowInstanceId: context.WorkflowExecutionContext.Id,
            StageName: stageName,
            Instructions: instructions,
            Mode: mode,
            RequiredCount: 1,
            RequiredPercent: null,
            Approvers: approvers,
            Actions: actions is { Count: > 0 } ? actions : DefaultActions,
            ActionMetadataJson: actionMetadata,
            ShortCircuitActions: null,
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
        ActorUserId.Set(context, stimulus?.ActorUserId);
        ActorPersonRefId.Set(context, stimulus?.ActorPersonRefId);
        Comment.Set(context, stimulus?.Comment);
        ActionInput.Set(context, ApprovalActivityJsonHelper.TryParseJsonObject(stimulus?.ActionInputJson));

        await context.CompleteActivityWithOutcomesAsync(outcome, "Done").ConfigureAwait(false);
    }
}
