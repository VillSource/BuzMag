using System.Reflection;
using Elsa.Workflows.UIHints.Dropdown;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Activities.OptionsProviders;

/// <summary>
/// Provides dropdown options for built-in <see cref="UserActionType"/> values in Elsa Studio.
/// Custom event names are configured via <see cref="CustomUserActionEvent"/>.
/// </summary>
public sealed class UserActionTypeOptionsProvider : DropDownOptionsProviderBase
{
    protected override ValueTask<ICollection<SelectListItem>> GetItemsAsync(
        PropertyInfo propertyInfo,
        object? context,
        CancellationToken cancellationToken)
    {
        ICollection<SelectListItem> items =
        [
            new SelectListItem("Submit", nameof(UserActionType.Submit)),
            new SelectListItem("Approve", nameof(UserActionType.Approve)),
            new SelectListItem("Reject", nameof(UserActionType.Reject)),
            new SelectListItem("Withdrawn", nameof(UserActionType.Withdrawn)),
            new SelectListItem("Return", nameof(UserActionType.Return)),
        ];

        return ValueTask.FromResult(items);
    }
}
