using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Constants;

namespace Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.ApproversCategory,
    Version = 1,
    DisplayName = "Manager Approver",
    Description = "Resolves the effective, direct, or dotted-line manager for the document's Anchor or Initiator."
)]
public sealed class ManagerApprover : ApproverResolutionBase
{
    [Input(
        DisplayName = "Manager Kind",
        Description = "Manager lookup strategy (EffectiveManager, DirectManager, or DottedLineManager).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ManagerApproverKind.EffectiveManager,
        Order = 1)]
    public Input<ManagerApproverKind> Kind { get; set; } = new(ManagerApproverKind.EffectiveManager);

    [Input(
        DisplayName = "Subject",
        Description = "Whose manager to resolve (Anchor = document owner, Initiator = submitter).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ApprovalSubjectKind.Anchor,
        Order = 2)]
    public Input<ApprovalSubjectKind> Subject { get; set; } = new(ApprovalSubjectKind.Anchor);

    [Input(
        DisplayName = "Fallback To Org Unit",
        Description = "Fall back to the subject's Organization Unit leadership when no direct manager seat is found.",
        DefaultValue = true,
        Order = 3)]
    public Input<bool> FallbackToOrgUnit { get; set; } = new(true);

    [Input(
        DisplayName = "Include Delegates",
        Description = "Include active position delegates alongside nominal managers.",
        DefaultValue = true,
        Order = 4)]
    public Input<bool> IncludeDelegates { get; set; } = new(true);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
        ManagerApproverKind kind = Kind.GetOrDefault(context);
        ApprovalSubjectKind subject = Subject.GetOrDefault(context);
        bool fallbackToOrgUnit = FallbackToOrgUnit.GetOrDefault(context);
        bool includeDelegates = IncludeDelegates.GetOrDefault(context);

        IReadOnlyList<ApproverTargetDto> resolved = await resolver
            .ResolveManagerAsync(
                context.WorkflowExecutionContext.Id,
                kind,
                subject,
                fallbackToOrgUnit,
                includeDelegates,
                context.CancellationToken)
            .ConfigureAwait(false);

        SetApproversResult(context, resolver, resolved);
    }
}
