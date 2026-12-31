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
    DisplayName = "Org Unit Approver",
    Description = "Resolves leadership approvers from the subject's Org Unit, an ancestor Org Unit, or a specific Org Unit."
)]
public sealed class OrgUnitApprover : ApproverResolutionBase
{
    [Input(
        DisplayName = "Scope",
        Description = "Organization Unit resolution scope (SubjectOrgUnit, AncestorOrgUnit, or SpecificOrgUnit).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = OrgUnitApproverScope.SubjectOrgUnit,
        Order = 1)]
    public Input<OrgUnitApproverScope> Scope { get; set; } = new(OrgUnitApproverScope.SubjectOrgUnit);

    [Input(
        DisplayName = "Subject",
        Description = "Document actor whose Organization Unit hierarchy is used (Anchor or Initiator).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ApprovalSubjectKind.Anchor,
        Order = 2)]
    public Input<ApprovalSubjectKind> Subject { get; set; } = new(ApprovalSubjectKind.Anchor);

    [Input(
        DisplayName = "Org Unit Ref ID (For Specific Scope)",
        Description = "Target Organization Unit Ref ID or Code when Scope is SpecificOrgUnit.",
        UIHint = InputUIHints.SingleLine,
        Order = 3)]
    public Input<string?> OrgUnitRefId { get; set; } = default!;

    [Input(
        DisplayName = "Ancestor Level",
        Description = "Levels above the subject's Org Unit to climb when Scope is AncestorOrgUnit (1 = parent OU).",
        DefaultValue = 1,
        Order = 4)]
    public Input<int> AncestorLevel { get; set; } = new(1);

    [Input(
        DisplayName = "Include Delegates",
        Description = "Include active position delegates alongside nominal Org Unit leaders.",
        DefaultValue = true,
        Order = 5)]
    public Input<bool> IncludeDelegates { get; set; } = new(true);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
        OrgUnitApproverScope scope = Scope.GetOrDefault(context);
        ApprovalSubjectKind subject = Subject.GetOrDefault(context);
        string? orgUnitRefId = WorkflowJsonHelper.NormalizeOptional(OrgUnitRefId.GetOrDefault(context));
        int ancestorLevel = AncestorLevel.GetOrDefault(context);
        bool includeDelegates = IncludeDelegates.GetOrDefault(context);

        IReadOnlyList<ApproverTargetDto> resolved = await resolver
            .ResolveOrgUnitAsync(
                context.WorkflowExecutionContext.Id,
                scope,
                subject,
                orgUnitRefId,
                ancestorLevel <= 0 ? 1 : ancestorLevel,
                includeDelegates,
                context.CancellationToken)
            .ConfigureAwait(false);

        SetApproversResult(context, resolver, resolved);
    }
}
