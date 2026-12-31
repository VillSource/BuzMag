using System.Reflection;
using Elsa.Workflows.UIHints.Dropdown;
using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Workflows.UIHandlers;

/// <summary>
/// Provides the valid single-decision modes for <c>AwaitReview</c> in Elsa Studio.
/// </summary>
public sealed class AwaitReviewModeOptionsProvider : DropDownOptionsProviderBase
{
    protected override ValueTask<ICollection<SelectListItem>> GetItemsAsync(
        PropertyInfo propertyInfo,
        object? context,
        CancellationToken cancellationToken)
    {
        ICollection<SelectListItem> items =
        [
            new SelectListItem("Single Reviewer", nameof(ApprovalStageMode.Single)),
            new SelectListItem("First Responder Wins", nameof(ApprovalStageMode.FirstResponder)),
        ];

        return ValueTask.FromResult(items);
    }
}
