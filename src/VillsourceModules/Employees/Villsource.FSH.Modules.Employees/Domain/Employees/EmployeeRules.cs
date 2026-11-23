using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Villsource.FSH.Modules.Employees.Domain.Employees;

internal static partial class EmployeeRules
{
    public const int MaxEmployeeCodeLength = 50;
    public const int MaxTitleLength = 50;
    public const int MaxNameLength = 100;
    public const int MaxNicknameLength = 50;
    public const int MaxEmailLength = 256;
    public const int MaxPhoneLength = 32;
    public const int MaxAvatarUrlLength = 1000;
    public const int MaxNationalityLength = 100;
    public const int MaxIdentityNumberLength = 50;
    public const int MaxEmergencyContactNameLength = 150;
    public const int MaxEmergencyContactRelationshipLength = 50;
    public const int MaxTerminationReasonLength = 500;
    public const int MaxEnumKeyLength = 32;
    public const int MaxUserIdLength = 128;

    [GeneratedRegex(@"^[A-Z0-9\-_]{2,50}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmployeeCodeRegex();

    public static bool IsValidEmployeeCode(string? code) =>
        !string.IsNullOrWhiteSpace(code) && EmployeeCodeRegex().IsMatch(code.Trim().ToUpperInvariant());

    public static string NormalizeAndValidateEmployeeCode(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var normalized = code.Trim().ToUpperInvariant();

        if (!EmployeeCodeRegex().IsMatch(normalized))
        {
            throw new ArgumentException(
                $"Employee code '{normalized}' must be 2-{MaxEmployeeCodeLength} uppercase alphanumeric characters, hyphens, or underscores.",
                nameof(code));
        }

        return normalized;
    }

    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Email addresses are normalized to lowercase.")]
    public static string NormalizeAndValidateEmail(string email, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > MaxEmailLength || !normalized.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid email address format.", paramName);
        }

        return normalized;
    }

    public static string? NormalizeOptionalEmail(string? email, string paramName)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return NormalizeAndValidateEmail(email, paramName);
    }

    public static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static void ValidateEmploymentDates(
        DateTimeOffset hireDate,
        DateTimeOffset? probationEndDate,
        DateTimeOffset? terminationDate)
    {
        var utcHire = hireDate.ToUniversalTime();
        if (probationEndDate.HasValue && probationEndDate.Value.ToUniversalTime() < utcHire)
        {
            throw new ArgumentException("ProbationEndDate cannot be earlier than HireDate.", nameof(probationEndDate));
        }

        if (terminationDate.HasValue && terminationDate.Value.ToUniversalTime() < utcHire)
        {
            throw new ArgumentException("TerminationDate cannot be earlier than HireDate.", nameof(terminationDate));
        }
    }
}
