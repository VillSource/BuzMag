using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Complete Approval",
    Description = "Finalizes the Approval Document with a terminal outcome and publishes ApprovalCompletedIntegrationEvent."
)]
public sealed class CompleteApproval : CodeActivity
{
    private const string DefaultOutcome = "Approved";

    [Input(
        DisplayName = "Outcome",
        Description = "Terminal approval outcome (e.g., Approved, Rejected, Returned, or a custom outcome).",
        UIHint = InputUIHints.SingleLine,
        DefaultValue = DefaultOutcome,
        Order = 1)]
    public Input<string> Outcome { get; set; } = new(DefaultOutcome);

    [Input(
        DisplayName = "Comment (Optional)",
        Description = "Optional final summary comment recorded on completion.",
        UIHint = InputUIHints.MultiLine,
        Order = 2)]
    public Input<string?> Comment { get; set; } = default!;

    [Input(
        DisplayName = "Result Payload (JSON, Optional)",
        Description = "Optional structured JSON payload delivered to the source module on completion.",
        UIHint = InputUIHints.JsonEditor,
        Order = 3)]
    public Input<string?> ResultPayloadJson { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string outcome = WorkflowJsonHelper.NormalizeOptional(Outcome.GetOrDefault(context)) ?? DefaultOutcome;
        string? comment = WorkflowJsonHelper.NormalizeOptional(Comment.GetOrDefault(context));
        string? resultPayloadJson = WorkflowJsonHelper.NormalizeOptional(ResultPayloadJson.GetOrDefault(context));

        CompleteApprovalDocumentRequest request = new(
            WorkflowInstanceId: context.WorkflowExecutionContext.Id,
            Outcome: outcome,
            Comment: comment,
            ResultPayloadJson: resultPayloadJson);

        await bridge
            .CompleteDocumentAsync(request, context.CancellationToken)
            .ConfigureAwait(false);
    }
}
