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

namespace Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.ApproversCategory,
    Version = 1,
    DisplayName = "Authority Limit Approver",
    Description = "Climbs the reporting line to resolve the first manager whose financial authority limit covers the required amount."
)]
public sealed class AuthorityLimitApprover : ApproverResolutionBase
{
    [Input(
        DisplayName = "Required Amount",
        Description = "Monetary amount that the approver's financial authority limit must cover.",
        Order = 1)]
    public Input<decimal> Amount { get; set; } = default!;

    [Input(
        DisplayName = "Currency (ISO-3)",
        Description = "ISO 3-letter currency code for the approval limit comparison.",
        UIHint = InputUIHints.SingleLine,
        DefaultValue = "THB",
        Order = 2)]
    public Input<string> Currency { get; set; } = new("THB");

    [Input(
        DisplayName = "Subject",
        Description = "Whose chain of command to traverse (Anchor or Initiator).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ApprovalSubjectKind.Anchor,
        Order = 3)]
    public Input<ApprovalSubjectKind> Subject { get; set; } = new(ApprovalSubjectKind.Anchor);

    [Input(
        DisplayName = "Include Delegates",
        Description = "Include active position delegates alongside nominal approvers.",
        DefaultValue = true,
        Order = 4)]
    public Input<bool> IncludeDelegates { get; set; } = new(true);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
        decimal amount = Amount.GetOrDefault(context);
        string currency = WorkflowJsonHelper.NormalizeOptional(Currency.GetOrDefault(context)) ?? "THB";
        ApprovalSubjectKind subject = Subject.GetOrDefault(context);
        bool includeDelegates = IncludeDelegates.GetOrDefault(context);

        IReadOnlyList<ApproverTargetDto> resolved = await resolver
            .ResolveByAuthorityLimitAsync(
                context.WorkflowExecutionContext.Id,
                amount,
                currency,
                subject,
                includeDelegates,
                context.CancellationToken)
            .ConfigureAwait(false);

        SetApproversResult(context, resolver, resolved);
    }
}
