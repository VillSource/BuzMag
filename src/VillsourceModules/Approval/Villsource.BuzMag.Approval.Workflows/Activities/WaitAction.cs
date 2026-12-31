using System.Text.Json.Nodes;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Activities.Internal;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Wait Action",
    Description = "StateMachine transition trigger that binds an action button (built-in or custom) to the active review stage."
)]
public sealed class WaitAction : Activity<JsonObject?>
{
    [Input(
        DisplayName = "Action",
        Description = "Action key that triggers this transition (e.g., Approve, Reject, Return, AskClarification).",
        UIHint = InputUIHints.SingleLine,
        DefaultValue = ApprovalBuiltInActions.Approve,
        Order = 1)]
    public Input<string> Action { get; set; } = new(ApprovalBuiltInActions.Approve);

    [Input(
        DisplayName = "Action Metadata (JSON)",
        Description = "Optional JSON metadata defining label, variant, requiresComment, and dynamic fields for this action button.",
        UIHint = InputUIHints.JsonEditor,
        DefaultValue = "{}",
        Order = 2)]
    public Input<string?> ActionMetadata { get; set; } = new("{}");

    [Output(Description = "Identity UserId of the reviewer who submitted this action.")]
    public Output<string?> ActorUserId { get; set; } = default!;

    [Output(Description = "Comment entered by the reviewer when submitting this action.")]
    public Output<string?> Comment { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string action = WorkflowJsonHelper.NormalizeOptional(Action.GetOrDefault(context))
            ?? ApprovalBuiltInActions.Approve;
        string? metadata = WorkflowJsonHelper.NormalizeOptional(ActionMetadata.GetOrDefault(context));

        Bookmark bookmark = context.CreateBookmark(new CreateBookmarkArgs
        {
            Callback = OnResumeAsync,
            AutoBurn = true,
        });

        BindStageActionTriggerRequest request = new(
            WorkflowInstanceId: context.WorkflowExecutionContext.Id,
            Action: action,
            ActionMetadataJson: metadata,
            BookmarkId: bookmark.Id);

        await bridge
            .BindStageActionTriggerAsync(request, context.CancellationToken)
            .ConfigureAwait(false);
    }

    private async ValueTask OnResumeAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        ApprovalResumeStimulus? stimulus = ApprovalActivityJsonHelper.GetResumeStimulus(context);
        context.SetResult(ApprovalActivityJsonHelper.TryParseJsonObject(stimulus?.ActionInputJson));
        ActorUserId.Set(context, stimulus?.ActorUserId);
        Comment.Set(context, stimulus?.Comment);

        await context.CompleteActivityAsync().ConfigureAwait(false);
    }
}
