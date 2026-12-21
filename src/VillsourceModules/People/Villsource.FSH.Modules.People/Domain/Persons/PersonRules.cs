using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Villsource.FSH.Modules.People.Domain.Persons;

public static partial class PersonRules
{
    public const int MaxTitleLength = 50;
    public const int MaxNameLength = 120;
    public const int MaxNicknameLength = 60;
    public const int MaxEmailLength = 256;
    public const int MaxPhoneLength = 40;
    public const int MaxUserIdLength = 128;
    public const int MaxFileRefLength = 64;
    public const int CountryCodeLength = 2;
    public const int MaxDocumentNumberLength = 80;
    public const int MaxRelationshipLength = 60;
    public const int MaxReasonLength = 500;

    [GeneratedRegex(@"^[A-Z]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex IsoCountryCodeRegex();

    public static string NormalizeRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{paramName} cannot be empty.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{paramName} cannot exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }

    public static string? NormalizeOptionalText(string? value, int? maxLength = null, string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (maxLength.HasValue && trimmed.Length > maxLength.Value)
        {
            throw new ArgumentException($"{paramName ?? "Value"} cannot exceed {maxLength.Value} characters.", paramName);
        }

        return trimmed;
    }

    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Email addresses are canonically stored in lowercase.")]
    public static string NormalizeAndValidateEmail(string email, string paramName)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email cannot be empty.", paramName);
        }

        var trimmed = email.Trim().ToLowerInvariant();
        if (trimmed.Length > MaxEmailLength || !MailAddress.TryCreate(trimmed, out _))
        {
            throw new ArgumentException($"'{email}' is not a valid email address.", paramName);
        }

        return trimmed;
    }

    public static string? NormalizeOptionalEmail(string? email, string paramName) =>
        string.IsNullOrWhiteSpace(email) ? null : NormalizeAndValidateEmail(email, paramName);

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        email.Trim().Length <= MaxEmailLength &&
        MailAddress.TryCreate(email.Trim(), out _);

    public static string NormalizeAndValidateCountryCode(string countryCode, string paramName)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            throw new ArgumentException("Country code cannot be empty.", paramName);
        }

        var normalized = countryCode.Trim().ToUpperInvariant();
        if (!IsoCountryCodeRegex().IsMatch(normalized))
        {
            throw new ArgumentException("Country code must be a 2-letter ISO 3166-1 alpha-2 code (e.g., TH, US, SG).", paramName);
        }

        return normalized;
    }

    public static string? NormalizeOptionalCountryCode(string? countryCode, string paramName) =>
        string.IsNullOrWhiteSpace(countryCode) ? null : NormalizeAndValidateCountryCode(countryCode, paramName);

    public static bool IsValidCountryCode(string? countryCode) =>
        !string.IsNullOrWhiteSpace(countryCode) && IsoCountryCodeRegex().IsMatch(countryCode.Trim().ToUpperInvariant());

    public static string FormatFullName(string title, string firstName, string? middleName, string lastName) =>
        string.IsNullOrWhiteSpace(middleName)
            ? $"{title} {firstName} {lastName}".Trim()
            : $"{title} {firstName} {middleName} {lastName}".Trim();
}
