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
    DisplayName = "Set Status",
    Description = "Updates the Approval Document's free-form business status and optionally notifies the source module."
)]
public sealed class SetStatus : CodeActivity
{
    [Input(
        DisplayName = "Status",
        Description = "Business status label to display on the Approval Document (e.g., PendingManager, FinanceReview).",
        UIHint = InputUIHints.SingleLine,
        Order = 1)]
    public Input<string> Status { get; set; } = default!;

    [Input(
        DisplayName = "Stage Name (Optional)",
        Description = "Optional stage name associated with this status transition.",
        UIHint = InputUIHints.SingleLine,
        Order = 2)]
    public Input<string?> StageName { get; set; } = default!;

    [Input(
        DisplayName = "Notify Source",
        Description = "Publish an ApprovalStatusChangedIntegrationEvent so the source module can synchronize its status.",
        DefaultValue = true,
        Order = 3)]
    public Input<bool> NotifySource { get; set; } = new(true);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string status = WorkflowJsonHelper.RequireNonEmpty(Status.GetOrDefault(context), nameof(Status));
        string? stageName = WorkflowJsonHelper.NormalizeOptional(StageName.GetOrDefault(context));
        bool notifySource = NotifySource.GetOrDefault(context);

        await bridge
            .SetDocumentStatusAsync(
                context.WorkflowExecutionContext.Id,
                status,
                stageName,
                notifySource,
                context.CancellationToken)
            .ConfigureAwait(false);
    }
}
