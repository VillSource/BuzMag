using System.Text.RegularExpressions;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public static partial class WorkRelationshipRules
{
    public const int MinWorkerCodeLength = 2;
    public const int MaxWorkerCodeLength = 40;
    public const int MaxReasonLength = 500;

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9\-_]{1,39}$", RegexOptions.CultureInvariant)]
    private static partial Regex WorkerCodeRegex();

    public static string NormalizeAndValidateWorkerCode(string workerCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerCode);
        var normalized = workerCode.Trim().ToUpperInvariant();
        if (!WorkerCodeRegex().IsMatch(normalized))
        {
            throw new ArgumentException(
                $"WorkerCode '{workerCode}' must be {MinWorkerCodeLength}-{MaxWorkerCodeLength} uppercase alphanumeric characters, hyphens, or underscores.",
                nameof(workerCode));
        }

        return normalized;
    }

    public static bool IsValidWorkerCode(string? workerCode) =>
        !string.IsNullOrWhiteSpace(workerCode) &&
        WorkerCodeRegex().IsMatch(workerCode.Trim().ToUpperInvariant());

    public static void ValidateLifecycleDates(
        DateTimeOffset hireDateUtc,
        DateTimeOffset? probationEndUtc,
        DateTimeOffset? expectedEndUtc,
        DateTimeOffset? terminationUtc)
    {
        if (probationEndUtc.HasValue && probationEndUtc.Value < hireDateUtc)
        {
            throw new ArgumentException("ProbationEndDate cannot be earlier than HireDate.", nameof(probationEndUtc));
        }

        if (expectedEndUtc.HasValue && expectedEndUtc.Value < hireDateUtc)
        {
            throw new ArgumentException("ExpectedEndDate cannot be earlier than HireDate.", nameof(expectedEndUtc));
        }

        if (terminationUtc.HasValue && terminationUtc.Value < hireDateUtc)
        {
            throw new ArgumentException("TerminationDate cannot be earlier than HireDate.", nameof(terminationUtc));
        }
    }
}
