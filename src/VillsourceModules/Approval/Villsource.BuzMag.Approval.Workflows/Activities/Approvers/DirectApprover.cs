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
    DisplayName = "Direct Approver",
    Description = "Resolves approvers directly by Identity User IDs, Person Ref IDs, or Position Ref IDs/Codes."
)]
public sealed class DirectApprover : ApproverResolutionBase
{
    [Input(
        DisplayName = "Kind",
        Description = "Type of target identifiers supplied in Target IDs (User, Person, or Position).",
        UIHint = InputUIHints.DropDown,
        DefaultValue = DirectApproverKind.User,
        Order = 1)]
    public Input<DirectApproverKind> Kind { get; set; } = new(DirectApproverKind.User);

    [Input(
        DisplayName = "Target IDs",
        Description = "List of Identity User IDs, Person Ref IDs, or Position Ref IDs/Codes to resolve.",
        Order = 2)]
    public Input<IReadOnlyList<string>> TargetIds { get; set; } = default!;

    [Input(
        DisplayName = "Include Acting",
        Description = "When resolving Position targets, include active acting incumbents and delegates.",
        DefaultValue = true,
        Order = 3)]
    public Input<bool> IncludeActing { get; set; } = new(true);

    [Input(
        DisplayName = "Document Type Code (Optional)",
        Description = "Optional document type code used to filter scoped position delegations.",
        UIHint = InputUIHints.SingleLine,
        Order = 4)]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
        DirectApproverKind kind = Kind.GetOrDefault(context);
        IReadOnlyList<string> targetIds = TargetIds.GetOrDefault(context) ?? [];
        bool includeActing = IncludeActing.GetOrDefault(context);
        string? documentTypeCode = WorkflowJsonHelper.NormalizeOptional(DocumentTypeCode.GetOrDefault(context));

        IReadOnlyList<ApproverTargetDto> resolved = await resolver
            .ResolveDirectAsync(kind, targetIds, includeActing, documentTypeCode, context.CancellationToken)
            .ConfigureAwait(false);

        SetApproversResult(context, resolver, resolved);
    }
}
