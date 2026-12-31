using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Send Notice",
    Description = "Requests an approval notice for the document Anchor, Initiator, Both, or specific Identity User IDs."
)]
public sealed class SendNotice : CodeActivity
{
    [Input(
        DisplayName = "To",
        Description = "Recipient selection (Anchor, Initiator, Both, or SpecificTargets).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = NoticeRecipientKind.Both,
        Order = 1)]
    public Input<NoticeRecipientKind> To { get; set; } = new(NoticeRecipientKind.Both);

    [Input(
        DisplayName = "Custom User IDs (Optional)",
        Description = "Identity User IDs to notify when To is set to SpecificTargets.",
        Order = 2)]
    public Input<IReadOnlyList<string>?> CustomUserIds { get; set; } = default!;

    [Input(
        DisplayName = "Title",
        Description = "Notification subject or headline.",
        UIHint = InputUIHints.SingleLine,
        Order = 3)]
    public Input<string> Title { get; set; } = default!;

    [Input(
        DisplayName = "Message",
        Description = "Notification body message.",
        UIHint = InputUIHints.MultiLine,
        Order = 4)]
    public Input<string> Message { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        NoticeRecipientKind recipientKind = To.GetOrDefault(context);
        IReadOnlyList<string>? customUserIds = CustomUserIds.GetOrDefault(context);
        string title = WorkflowJsonHelper.RequireNonEmpty(Title.GetOrDefault(context), nameof(Title));
        string message = WorkflowJsonHelper.RequireNonEmpty(Message.GetOrDefault(context), nameof(Message));

        await bridge
            .SendNoticeAsync(
                context.WorkflowExecutionContext.Id,
                recipientKind,
                customUserIds,
                title,
                message,
                context.CancellationToken)
            .ConfigureAwait(false);
    }
}
