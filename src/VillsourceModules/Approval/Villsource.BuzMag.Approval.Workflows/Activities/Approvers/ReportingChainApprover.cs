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
    DisplayName = "Reporting Line Approver",
    Description = "Resolves either every manager in the upward reporting line or the first manager meeting a minimum job grade."
)]
public sealed class ReportingChainApprover : ApproverResolutionBase
{
    [Input(
        DisplayName = "Mode",
        Description = "AnyInReportingLine returns all managers up the chain; MinJobGrade finds the first manager meeting rank/category.",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ReportingChainMode.AnyInReportingLine,
        Order = 1)]
    public Input<ReportingChainMode> Mode { get; set; } = new(ReportingChainMode.AnyInReportingLine);

    [Input(
        DisplayName = "Subject",
        Description = "Whose reporting line to walk (Anchor or Initiator).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ApprovalSubjectKind.Anchor,
        Order = 2)]
    public Input<ApprovalSubjectKind> Subject { get; set; } = new(ApprovalSubjectKind.Anchor);

    [Input(
        DisplayName = "Min Rank Order (Optional)",
        Description = "Minimum numeric JobGrade rank order when Mode is MinJobGrade.",
        Order = 3)]
    public Input<int?> MinRankOrder { get; set; } = default!;

    [Input(
        DisplayName = "Min Level Category (Optional)",
        Description = "Minimum JobGrade level category key when Mode is MinJobGrade (e.g., Executive, Director).",
        UIHint = InputUIHints.SingleLine,
        Order = 4)]
    public Input<string?> MinLevelCategory { get; set; } = default!;

    [Input(
        DisplayName = "Max Depth",
        Description = "Maximum reporting hierarchy hops to traverse.",
        DefaultValue = 10,
        Order = 5)]
    public Input<int> MaxDepth { get; set; } = new(10);

    [Input(
        DisplayName = "Include Delegates",
        Description = "Include active position delegates alongside nominal managers.",
        DefaultValue = true,
        Order = 6)]
    public Input<bool> IncludeDelegates { get; set; } = new(true);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
        ReportingChainMode mode = Mode.GetOrDefault(context);
        ApprovalSubjectKind subject = Subject.GetOrDefault(context);
        int? minRankOrder = MinRankOrder.GetOrDefault(context);
        string? minLevelCategory = WorkflowJsonHelper.NormalizeOptional(MinLevelCategory.GetOrDefault(context));
        int maxDepth = MaxDepth.GetOrDefault(context);
        bool includeDelegates = IncludeDelegates.GetOrDefault(context);

        IReadOnlyList<ApproverTargetDto> resolved = await resolver
            .ResolveReportingChainAsync(
                context.WorkflowExecutionContext.Id,
                mode,
                subject,
                minRankOrder,
                minLevelCategory,
                maxDepth <= 0 ? 10 : maxDepth,
                includeDelegates,
                context.CancellationToken)
            .ConfigureAwait(false);

        SetApproversResult(context, resolver, resolved);
    }
}
