namespace Villsource.FSH.Modules.People.Domain.CostAllocations;

public static class CostAllocationRules
{
    public const int MaxCodeLength = 64;
    public const int MaxReasonLength = 500;
    public const decimal ExpectedTotalPercentage = 100.00m;

    public static void ValidateLines(IReadOnlyCollection<(string CostCenterRefId, string CostCenterCode, decimal Percentage)> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.Count == 0)
        {
            throw new ArgumentException("A cost allocation schedule must contain at least one Cost Center line.", nameof(lines));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        decimal total = 0m;

        foreach (var (refId, code, pct) in lines)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(refId);
            ArgumentException.ThrowIfNullOrWhiteSpace(code);

            if (!seen.Add(refId.Trim()))
            {
                throw new InvalidOperationException($"Duplicate Cost Center '{refId}' in cost allocation schedule.");
            }

            if (pct <= 0m || pct > 100m)
            {
                throw new ArgumentOutOfRangeException(nameof(lines), "Each Cost Center allocation line percentage must be between 0.01 and 100.00.");
            }

            total += decimal.Round(pct, 2);
        }

        if (total != ExpectedTotalPercentage)
        {
            throw new InvalidOperationException($"Cost Center allocation percentages must sum to exactly 100.00% (actual: {total:F2}%).");
        }
    }
}
