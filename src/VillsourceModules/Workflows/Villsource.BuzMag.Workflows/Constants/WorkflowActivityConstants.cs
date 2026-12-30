using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Constants;

public static class WorkflowActivityConstants
{
    public const string Category = "BuzMag Workflows";
    private const string UserActionEventPrefix = UserActionTypeJsonConverter.EventNamePrefix;
    private const string CustomActionPrefix = "custom:";
    private const string CustomUserActionEventPrefix = $"{UserActionEventPrefix}{CustomActionPrefix}";

    public static string BuildUserActionEventName(UserActionType action)
    {
#pragma warning disable CA1308 // Event names intentionally use lowercase kebab-case format (user-action:<action>).
        return BuildCustomEventName(action.ToString().ToLowerInvariant());
#pragma warning restore CA1308
    }

    public static string BuildUserActionEventName(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        return ResolveUserActionTarget(action).EventName;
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
            trimmed = trimmed[UserActionEventPrefix.Length..].Trim();
        }

        if (trimmed.StartsWith(CustomActionPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed[CustomActionPrefix.Length..].Trim();
        }

        return trimmed;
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

        string customActionValue = BuildCustomActionValue(action);
        return (
            IsCustom: true,
            EventName: $"{UserActionEventPrefix}{customActionValue}",
            ActionName: customActionValue);
    }

    private static string BuildCustomActionValue(string customActionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customActionName);

        string actionName = StripEventPrefix(customActionName);
#pragma warning disable CA1308 // Custom action values intentionally use lowercase format (custom:<action>).
        return $"{CustomActionPrefix}{actionName.ToLowerInvariant()}";
#pragma warning restore CA1308
    }

    private static string BuildCustomEventName(string eventName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);

        string trimmed = eventName.Trim();
        return trimmed.StartsWith(UserActionEventPrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : $"{UserActionEventPrefix}{trimmed}";
    }

    private static bool TryParseBuiltInAction(string action, out UserActionType actionType)
    {
        actionType = default;
        if (string.IsNullOrWhiteSpace(action))
        {
            return false;
        }

        string trimmed = action.Trim();
        if (trimmed.StartsWith(CustomUserActionEventPrefix, StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith(CustomActionPrefix, StringComparison.OrdinalIgnoreCase))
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
}
