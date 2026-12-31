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

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Escalate Review",
    Description = "Reassigns pending reviews on the active stage to fallback approvers (defaults to the Anchor's Org Unit manager)."
)]
public sealed class EscalateReview : CodeActivity<bool>
{
    private const string DefaultReason = "Review SLA exceeded.";

    [Input(
        DisplayName = "Fallback Approvers (Optional)",
        Description = "Fallback approvers to escalate to. Defaults to the Anchor's Org Unit Manager when left unset.",
        Order = 1)]
    public Input<IReadOnlyList<ApproverTargetDto>?> FallbackApprovers { get; set; } = default!;

    [Input(
        DisplayName = "Reason",
        Description = "Audit note recorded for the escalation.",
        UIHint = InputUIHints.MultiLine,
        DefaultValue = DefaultReason,
        Order = 2)]
    public Input<string> Reason { get; set; } = new(DefaultReason);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string instanceId = context.WorkflowExecutionContext.Id;
        IReadOnlyList<ApproverTargetDto>? fallbackApprovers = FallbackApprovers.GetOrDefault(context);
        string reason = WorkflowJsonHelper.NormalizeOptional(Reason.GetOrDefault(context)) ?? DefaultReason;

        if (fallbackApprovers is null || fallbackApprovers.Count == 0)
        {
            IApproverResolverService resolver = context.GetRequiredService<IApproverResolverService>();
            fallbackApprovers = await resolver
                .ResolveOrgUnitAsync(
                    instanceId,
                    OrgUnitApproverScope.SubjectOrgUnit,
                    ApprovalSubjectKind.Anchor,
                    specificOrgUnitRefId: null,
                    ancestorLevel: 1,
                    includeDelegates: true,
                    cancellationToken: context.CancellationToken)
                .ConfigureAwait(false);
        }

        EscalateStageRequest request = new(instanceId, fallbackApprovers, reason);
        bool escalated = await bridge
            .EscalateActiveStageAsync(request, context.CancellationToken)
            .ConfigureAwait(false);

        context.SetResult(escalated);
    }
}
