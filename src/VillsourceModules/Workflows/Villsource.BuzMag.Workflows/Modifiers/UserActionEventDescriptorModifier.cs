using Elsa.Workflows;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Workflows.Activities;

namespace Villsource.BuzMag.Workflows.Modifiers;

/// <summary>
/// Hides the raw <c>eventName</c> input on <see cref="UserActionEvent"/> and <see cref="CustomUserActionEvent"/>
/// so event names are always derived using the fixed <c>user-action:&lt;action-name&gt;</c> format.
/// </summary>
public sealed class UserActionEventDescriptorModifier : IActivityDescriptorModifier
{
    public void Modify(ActivityDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        if (descriptor.ClrType != typeof(UserActionEvent) &&
            descriptor.ClrType != typeof(CustomUserActionEvent))
        {
            return;
        }

        var eventNameInput = descriptor.Inputs.FirstOrDefault(
            i => string.Equals(i.Name, nameof(UserActionActivityBase.EventName), StringComparison.OrdinalIgnoreCase));

        if (eventNameInput is not null)
        {
            eventNameInput.IsBrowsable = false;
            eventNameInput.IsReadOnly = true;
        }
    }
}
