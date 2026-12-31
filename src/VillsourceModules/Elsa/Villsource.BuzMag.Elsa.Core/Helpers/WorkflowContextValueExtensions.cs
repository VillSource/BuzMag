using Elsa.Workflows;

namespace Villsource.BuzMag.Elsa.Core.Helpers;

/// <summary>
/// High-performance, allocation-minimal string resolution helpers for <see cref="ActivityExecutionContext"/>
/// inputs, properties, and workflow variables.
/// </summary>
public static class WorkflowContextValueExtensions
{
    /// <summary>
    /// Resolves a non-empty trimmed string from workflow inputs, then workflow variables,
    /// then workflow properties (exact match first, then case-insensitive).
    /// </summary>
    public static string? TryResolveWorkflowValue(this ActivityExecutionContext context, string key)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return TryGetNonEmptyString(context.WorkflowExecutionContext.Input, key)
            ?? WorkflowVariableExtensions.TryGetVariableStringCore(context, key)
            ?? TryGetNonEmptyString(context.WorkflowExecutionContext.Properties, key);
    }

    /// <summary>
    /// Resolves a non-empty trimmed string from workflow inputs (exact match first, then case-insensitive).
    /// </summary>
    public static string? TryGetWorkflowInputString(this ActivityExecutionContext context, string key)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return TryGetNonEmptyString(context.WorkflowExecutionContext.Input, key);
    }

    /// <summary>
    /// Resolves a non-empty trimmed string from workflow properties (exact match first, then case-insensitive).
    /// </summary>
    public static string? TryGetWorkflowPropertyString(this ActivityExecutionContext context, string key)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return TryGetNonEmptyString(context.WorkflowExecutionContext.Properties, key);
    }

    internal static bool TryNormalizeNonEmptyString(object? value, out string? normalized)
    {
        if (value is not string text)
        {
            normalized = null;
            return false;
        }

        ReadOnlySpan<char> trimmed = text.AsSpan().Trim();
        if (trimmed.IsEmpty)
        {
            normalized = null;
            return false;
        }

        normalized = trimmed.Length == text.Length ? text : trimmed.ToString();
        return true;
    }

    private static string? TryGetNonEmptyString(IDictionary<string, object> dictionary, string key)
    {
        if (dictionary.Count == 0)
        {
            return null;
        }

        if (dictionary.TryGetValue(key, out object? directValue) &&
            TryNormalizeNonEmptyString(directValue, out string? directText))
        {
            return directText;
        }

        return dictionary is Dictionary<string, object> concrete
            ? FindCaseInsensitive(concrete, key)
            : FindCaseInsensitive(dictionary, key);
    }

    private static string? FindCaseInsensitive(Dictionary<string, object> dictionary, string key)
    {
        if (ReferenceEquals(dictionary.Comparer, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        foreach (KeyValuePair<string, object> entry in dictionary)
        {
            if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase) &&
                TryNormalizeNonEmptyString(entry.Value, out string? text))
            {
                return text;
            }
        }

        return null;
    }

    private static string? FindCaseInsensitive(IDictionary<string, object> dictionary, string key)
    {
        foreach (KeyValuePair<string, object> entry in dictionary)
        {
            if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase) &&
                TryNormalizeNonEmptyString(entry.Value, out string? text))
            {
                return text;
            }
        }

        return null;
    }
}
