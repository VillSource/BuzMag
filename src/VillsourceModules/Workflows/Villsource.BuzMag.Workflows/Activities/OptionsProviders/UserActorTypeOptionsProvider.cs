using Elsa.Workflows.UIHints.Dropdown;
using System.Reflection;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Activities.OptionsProviders;

public sealed class UserActorTypeOptionsProvider : DropDownOptionsProviderBase
{
    protected override ValueTask<ICollection<SelectListItem>> GetItemsAsync(
        PropertyInfo propertyInfo,
        object? context,
        CancellationToken cancellationToken)
    {
        ICollection<SelectListItem> items =
        [
            new ("Direct User", nameof(UserActorType.DirectUser)),
            new ("Direct Employee", nameof(UserActorType.DirectEmployee)),
            new ("Direct Manager", nameof(UserActorType.DirectManager)),
            new ("Direct OU Manager", nameof(UserActorType.DirectOuManager)),
            new ("Reporting Line", nameof(UserActorType.ReportingLine)),
            new ("Organization Unit Ancestor", nameof(UserActorType.OuAncestor)),
        ];

        return ValueTask.FromResult(items);
    }
}