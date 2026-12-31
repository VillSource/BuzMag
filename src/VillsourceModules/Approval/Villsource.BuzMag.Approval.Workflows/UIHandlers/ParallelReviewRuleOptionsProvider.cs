using System.Reflection;
using Elsa.Workflows.UIHints.Dropdown;
using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Workflows.UIHandlers;

/// <summary>
/// Provides the concurrent multi-reviewer quorum rules for <c>ParallelReview</c> in Elsa Studio.
/// </summary>
public sealed class ParallelReviewRuleOptionsProvider : DropDownOptionsProviderBase
{
    protected override ValueTask<ICollection<SelectListItem>> GetItemsAsync(
        PropertyInfo propertyInfo,
        object? context,
        CancellationToken cancellationToken)
    {
        ICollection<SelectListItem> items =
        [
            new SelectListItem("Parallel — All Must Approve", nameof(ApprovalStageMode.ParallelAll)),
            new SelectListItem("Parallel — Quorum Count", nameof(ApprovalStageMode.ParallelQuorum)),
            new SelectListItem("Parallel — Quorum Percentage", nameof(ApprovalStageMode.ParallelPercent)),
            new SelectListItem("Parallel — Collect All Feedback First", nameof(ApprovalStageMode.ParallelCollectAll)),
        ];

        return ValueTask.FromResult(items);
    }
}
