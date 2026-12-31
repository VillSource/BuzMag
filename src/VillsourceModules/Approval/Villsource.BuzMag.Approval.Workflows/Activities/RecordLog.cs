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
    DisplayName = "Record Log",
    Description = "Appends a system or auto-decision audit log entry to the Approval Document's timeline."
)]
public sealed class RecordLog : CodeActivity
{
    [Input(
        DisplayName = "Action",
        Description = "Short action label recorded in the timeline (e.g., AutoApproved, SlaEscalated).",
        UIHint = InputUIHints.SingleLine,
        Order = 1)]
    public Input<string> Action { get; set; } = default!;

    [Input(
        DisplayName = "Note",
        Description = "Human-readable audit note explaining what occurred.",
        UIHint = InputUIHints.MultiLine,
        Order = 2)]
    public Input<string> Note { get; set; } = default!;

    [Input(
        DisplayName = "Data (JSON, Optional)",
        Description = "Optional structured JSON metadata stored alongside the audit log entry.",
        UIHint = InputUIHints.JsonEditor,
        Order = 3)]
    public Input<string?> DataJson { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string action = WorkflowJsonHelper.RequireNonEmpty(Action.GetOrDefault(context), nameof(Action));
        string note = WorkflowJsonHelper.RequireNonEmpty(Note.GetOrDefault(context), nameof(Note));
        string? dataJson = WorkflowJsonHelper.NormalizeOptional(DataJson.GetOrDefault(context));

        await bridge
            .AppendSystemLogAsync(
                context.WorkflowExecutionContext.Id,
                action,
                note,
                dataJson,
                context.CancellationToken)
            .ConfigureAwait(false);
    }
}
