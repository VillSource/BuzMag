using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;

namespace Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

/// <summary>
/// Shared base class for grouped approver resolution activities that supports optional chaining via <see cref="MergeWith"/>.
/// </summary>
public abstract class ApproverResolutionBase : CodeActivity<IReadOnlyList<ApproverTargetDto>>
{
    [Input(
        DisplayName = "Merge With (Optional)",
        Description = "Optional list of previously resolved approvers to combine and deduplicate with.",
        Order = 99)]
    public Input<IReadOnlyList<ApproverTargetDto>?> MergeWith { get; set; } = default!;

    [Output(Description = "True when at least one approver is available after merging and deduplication.")]
    public Output<bool> Found { get; set; } = default!;

    protected void SetApproversResult(
        ActivityExecutionContext context,
        IApproverResolverService resolver,
        IReadOnlyList<ApproverTargetDto> resolved)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(resolved);

        IReadOnlyList<ApproverTargetDto>? existing = MergeWith.GetOrDefault(context);
        IReadOnlyList<ApproverTargetDto> merged = resolver.MergeAndDeduplicate(existing, resolved);

        context.SetResult(merged);
        Found.Set(context, merged.Count > 0);
    }
}
