namespace Villsource.BuzMag.Leave.Domain;

internal static class LeaveRules
{
    public const int MaxCodeLength = 50;
    public const int MaxNameLength = 200;
    public const int MaxRequestNoLength = 64;
    public const int MaxReasonLength = 1000;
    public const int MaxRemarkLength = 500;
    public const int MaxTriggerKeyLength = 100;
    public const int MaxWorkflowDefinitionIdLength = 128;
    public const int MaxWorkflowInstanceIdLength = 128;
    public const int MaxCorrelationIdLength = 150;
    public const int MaxExternalWorkflowStatusLength = 64;
    public const int MaxResolvedDayTypeLength = 40;
    public const int MaxActorIdLength = 128;
    public const int MaxErrorMessageLength = 2000;
    public const int MaxEnumKeyLength = 40;
    public const int MaxRefIdLength = 64;

    public const string DefaultTriggerKey = "Leave.RequestSubmitted";

    public static string NormalizeCode(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Code cannot be empty.", paramName);
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > MaxCodeLength)
        {
            throw new ArgumentException($"Code cannot exceed {MaxCodeLength} characters.", paramName);
        }

        return normalized;
    }

    public static string NormalizeRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be empty.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value cannot exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }

    public static string? NormalizeOptionalText(string? value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value cannot exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }
}
