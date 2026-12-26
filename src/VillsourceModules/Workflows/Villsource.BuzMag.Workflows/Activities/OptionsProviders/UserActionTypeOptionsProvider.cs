using System.Reflection;
using Elsa.Workflows.UIHints.Dropdown;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Activities.OptionsProviders;

/// <summary>
/// Provides dropdown options for built-in <see cref="UserActionType"/> values in Elsa Studio.
/// Any custom string value not in this list is automatically normalized to <c>custom:&lt;action&gt;</c>.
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
            new SelectListItem("Withdraw", nameof(UserActionType.Withdraw)),
            new SelectListItem("Return", nameof(UserActionType.Return)),
        ];

        return ValueTask.FromResult(items);
    }
}
