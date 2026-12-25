using System.Text.RegularExpressions;

namespace Villsource.BuzMag.MasterData.Domain.Common;

internal static partial class MasterDataCodeRules
{
    [GeneratedRegex("^[A-Z0-9][A-Z0-9_\\-\\.]*$", RegexOptions.CultureInvariant)]
    private static partial Regex CodeRegex();

    internal static string NormalizeCode(string code, string paramName, int maxLength = 50)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code cannot be null or whitespace.", paramName);
        }
        var normalized = code.Trim().ToUpperInvariant();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"Code '{normalized}' exceeds maximum length of {maxLength}.", paramName);
        }

        if (!CodeRegex().IsMatch(normalized))
        {
            throw new ArgumentException(
                $"Code '{code}' may contain only uppercase letters, digits, '_', '-', and '.'.",
                paramName);
        }

        return normalized;
    }

    internal static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static string? NormalizeOptionalUpper(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
