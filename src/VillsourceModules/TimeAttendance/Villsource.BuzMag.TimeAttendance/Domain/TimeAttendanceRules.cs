namespace Villsource.BuzMag.TimeAttendance.Domain;

internal static class TimeAttendanceRules
{
    public const int MaxCodeLength = 40;
    public const int MaxNameLength = 200;
    public const int MaxColorHexLength = 20;
    public const int MaxNoteLength = 500;
    public const int MaxSmartEnumKeyLength = 40;
    public const int MaxRefIdLength = 64;

    public static string NormalizeCode(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }

        string normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > MaxCodeLength)
        {
            throw new ArgumentException($"Code must not exceed {MaxCodeLength} characters.", paramName);
        }

        return normalized;
    }

    public static string NormalizeRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }

        string normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"Value must not exceed {maxLength} characters.", paramName);
        }

        return normalized;
    }

    public static string? NormalizeOptionalText(string? value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"Value must not exceed {maxLength} characters.", paramName);
        }

        return normalized;
    }
}
