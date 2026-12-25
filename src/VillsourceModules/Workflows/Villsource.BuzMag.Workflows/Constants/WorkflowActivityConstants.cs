using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Constants;

public static class WorkflowActivityConstants
{
    public const string Category = "BuzMag Workflows";
    public const string UserActionEventPrefix = UserActionTypeJsonConverter.EventNamePrefix;

    public static string BuildUserActionEventName(UserActionType action, string? customActionName = null)
    {
        if (action == UserActionType.Custom && !string.IsNullOrWhiteSpace(customActionName))
        {
            return BuildCustomEventName(customActionName);
        }

#pragma warning disable CA1308 // Event names intentionally use lowercase kebab-case format (user-action:<action>).
        return BuildCustomEventName(action.ToString().ToLowerInvariant());
#pragma warning restore CA1308
    }

    public static string BuildUserActionEventName(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
#pragma warning disable CA1308 // Event names intentionally use lowercase kebab-case format (user-action:<action>).
        return BuildCustomEventName(action.Trim().ToLowerInvariant());
#pragma warning restore CA1308
    }

    public static string BuildCustomEventName(string eventName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);

        string trimmed = eventName.Trim();
        return trimmed.StartsWith(UserActionEventPrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : $"{UserActionEventPrefix}{trimmed}";
    }

    public static string ResolveActionName(UserActionType action, string? customActionName)
    {
        if (action == UserActionType.Custom && !string.IsNullOrWhiteSpace(customActionName))
        {
            return customActionName.Trim();
        }

        return action.ToString();
    }
}
