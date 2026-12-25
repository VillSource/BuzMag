using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Constants;

public static class WorkflowActivityConstants
{
    public const string Category = "BuzMag Workflows";
    public const string UserActionEventPrefix = UserActionTypeJsonConverter.EventNamePrefix;
    public const string CustomUserActionEventPrefix = $"{UserActionEventPrefix}custom:";

    public static string BuildUserActionEventName(UserActionType action, string? customActionName = null)
    {
        if (action == UserActionType.Custom && !string.IsNullOrWhiteSpace(customActionName))
        {
            return BuildCustomUserActionEventName(customActionName);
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

    public static string BuildCustomUserActionEventName(string customActionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customActionName);

        string actionName = StripEventPrefix(customActionName);
#pragma warning disable CA1308 // Event names intentionally use lowercase format (user-action:custom:<action>).
        return $"{CustomUserActionEventPrefix}{actionName.ToLowerInvariant()}";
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

    public static string StripEventPrefix(string eventName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);

        string trimmed = eventName.Trim();
        if (trimmed.StartsWith(CustomUserActionEventPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed[CustomUserActionEventPrefix.Length..].Trim();
        }

        if (trimmed.StartsWith(UserActionEventPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed[UserActionEventPrefix.Length..].Trim();
        }

        return trimmed;
    }

    public static bool TryParseBuiltInAction(string action, out UserActionType actionType)
    {
        actionType = default;
        if (string.IsNullOrWhiteSpace(action))
        {
            return false;
        }

        string trimmed = action.Trim();
        if (trimmed.StartsWith(CustomUserActionEventPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string normalized = trimmed.StartsWith(UserActionEventPrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed[UserActionEventPrefix.Length..].Trim()
            : trimmed;

        return Enum.TryParse(normalized, ignoreCase: true, out actionType) &&
               Enum.IsDefined(actionType) &&
               actionType != UserActionType.Custom;
    }

    public static (bool IsCustom, string EventName, string ActionName) ResolveUserActionTarget(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        if (TryParseBuiltInAction(action, out var builtInAction))
        {
            return (
                IsCustom: false,
                EventName: BuildUserActionEventName(builtInAction),
                ActionName: builtInAction.ToString());
        }

        string customName = StripEventPrefix(action);
        return (
            IsCustom: true,
            EventName: BuildCustomUserActionEventName(customName),
            ActionName: customName);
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
