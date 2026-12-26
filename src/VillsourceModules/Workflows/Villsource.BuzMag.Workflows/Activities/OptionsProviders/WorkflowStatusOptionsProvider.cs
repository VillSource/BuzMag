using System.Reflection;
using Elsa.Workflows.UIHints.Dropdown;
using Villsource.BuzMag.Workflows.Contracts.Events;

namespace Villsource.BuzMag.Workflows.Activities.OptionsProviders;

/// <summary>
/// Provides dropdown options for built-in <see cref="WorkflowStatusType"/> values in Elsa Studio,
/// aligned with <see cref="Contracts.v1.UserActions.UserActionType"/> outcomes
/// (e.g., <c>Return</c> -> <c>Returned</c>, <c>Withdraw</c> -> <c>Withdrawn</c>).
/// </summary>
public sealed class WorkflowStatusOptionsProvider : DropDownOptionsProviderBase
{
    protected override ValueTask<ICollection<SelectListItem>> GetItemsAsync(
        PropertyInfo propertyInfo,
        object? context,
        CancellationToken cancellationToken)
    {
        ICollection<SelectListItem> items =
        [
            new SelectListItem("Submitted", nameof(WorkflowStatusType.Submitted)),
            new SelectListItem("Approved", nameof(WorkflowStatusType.Approved)),
            new SelectListItem("Rejected", nameof(WorkflowStatusType.Rejected)),
            new SelectListItem("Withdrawn", nameof(WorkflowStatusType.Withdrawn)),
            new SelectListItem("Returned", nameof(WorkflowStatusType.Returned)),
            new SelectListItem("Cancelled", nameof(WorkflowStatusType.Cancelled)),
        ];

        return ValueTask.FromResult(items);
    }
}
