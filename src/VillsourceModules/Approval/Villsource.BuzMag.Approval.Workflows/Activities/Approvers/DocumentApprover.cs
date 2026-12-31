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
    DisplayName = "Document Actor Approver",
    Description = "Resolves the Approval Document's Anchor (document owner) or Initiator (submitter) as an approver."
)]
public sealed class DocumentApprover : ApproverResolutionBase
{
    [Input(
        DisplayName = "Actor Role",
        Description = "Which document actor to resolve (Anchor = document owner, Initiator = submitter).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = ApprovalSubjectKind.Anchor,
        Order = 1)]
    public Input<ApprovalSubjectKind> Role { get; set; } = new(ApprovalSubjectKind.Anchor);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
        ApprovalSubjectKind role = Role.GetOrDefault(context);

        IReadOnlyList<ApproverTargetDto> resolved = await resolver
            .ResolveDocumentActorAsync(context.WorkflowExecutionContext.Id, role, context.CancellationToken)
            .ConfigureAwait(false);

        SetApproversResult(context, resolver, resolved);
    }
}
