using System.Text.RegularExpressions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;

namespace Villsource.FSH.Modules.Employees.Domain.Contracts;

internal static partial class ContractRules
{
    public const int MaxContractNumberLength = 64;
    public const int MaxEnumKeyLength = 32;
    public const int MaxCurrencyLength = 3;
    public const int MaxWorkScheduleLength = 200;
    public const int MaxWorkLocationLength = 250;
    public const int MaxDocumentFileRefIdLength = 128;
    public const int MaxNotesLength = 2000;
    public const int MaxTerminationReasonLength = 500;

    [GeneratedRegex(@"^[A-Z0-9\-_/]{2,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex ContractNumberRegex();

    public static bool IsValidContractNumber(string? number) =>
        !string.IsNullOrWhiteSpace(number) && ContractNumberRegex().IsMatch(number.Trim().ToUpperInvariant());

    public static string NormalizeAndValidateContractNumber(string contractNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contractNumber);
        var normalized = contractNumber.Trim().ToUpperInvariant();

        if (!ContractNumberRegex().IsMatch(normalized))
        {
            throw new ArgumentException(
                $"ContractNumber '{normalized}' must be 2-{MaxContractNumberLength} uppercase alphanumeric characters, hyphens, underscores, or slashes.",
                nameof(contractNumber));
        }

        return normalized;
    }

    public static (DateTimeOffset StartDate, DateTimeOffset? EndDate) NormalizeAndValidateDates(
        ContractType contractType,
        DateTimeOffset startDate,
        DateTimeOffset? endDate)
    {
        var utcStart = startDate.ToUniversalTime();
        var utcEnd = endDate?.ToUniversalTime();

        if (contractType.RequiresEndDate && !utcEnd.HasValue)
        {
            throw new ArgumentException($"Contract type '{contractType.Key}' requires an EndDate.", nameof(endDate));
        }

        if (utcEnd.HasValue && utcEnd.Value < utcStart)
        {
            throw new ArgumentException("EndDate cannot be earlier than StartDate.", nameof(endDate));
        }

        return (utcStart, utcEnd);
    }

    public static string? NormalizeAndValidateCurrency(decimal? baseSalary, string? currency)
    {
        if (baseSalary.HasValue && baseSalary.Value < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(baseSalary), "BaseSalary cannot be negative.");
        }

        var normalized = string.IsNullOrWhiteSpace(currency) ? null : currency.Trim().ToUpperInvariant();
        if (baseSalary.HasValue && normalized is null)
        {
            throw new ArgumentException("Currency is required when BaseSalary is specified.", nameof(currency));
        }

        if (normalized is not null && normalized.Length != MaxCurrencyLength)
        {
            throw new ArgumentException("Currency must be a 3-letter ISO currency code.", nameof(currency));
        }

        return normalized;
    }
}
