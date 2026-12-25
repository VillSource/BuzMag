using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class SequenceResetPolicy
{
    public static readonly SequenceResetPolicy Never = new("NEVER", "Never Reset", "Continuous running sequence without periodic reset.", "GLOBAL", false, false, 1);
    public static readonly SequenceResetPolicy Yearly = new("YEARLY", "Yearly (Calendar)", "Resets to StartNumber every January 1.", "Y:2026", false, false, 2);
    public static readonly SequenceResetPolicy FiscalYearly = new("FISCAL_YEARLY", "Fiscal Yearly", "Resets on the first day of FiscalYearStartMonth.", "FY:2026", true, false, 3);
    public static readonly SequenceResetPolicy HalfYearly = new("HALF_YEARLY", "Half-Yearly (H1/H2)", "Resets every 6 months (Jan/Jul or fiscal H1/H2).", "HY:2026-H2", true, false, 4);
    public static readonly SequenceResetPolicy Quarterly = new("QUARTERLY", "Quarterly (Q1-Q4)", "Resets every 3 months (calendar or fiscal quarters).", "Q:2026-Q4", true, false, 5);
    public static readonly SequenceResetPolicy Monthly = new("MONTHLY", "Monthly", "Resets on the 1st day of every month.", "M:2026-12", false, false, 6);
    public static readonly SequenceResetPolicy Weekly = new("WEEKLY", "Weekly", "Resets every week on ResetDayOfWeek (ISO-8601 when Monday).", "W:2026-W52", false, true, 7);
    public static readonly SequenceResetPolicy Daily = new("DAILY", "Daily", "Resets every day at 00:00 in the rule's TimeZoneId.", "D:2026-12-25", false, false, 8);

    public string DisplayName { get; }
    public string Description { get; }
    public string ExampleBucketKey { get; }
    public bool UsesFiscalMonth { get; }
    public bool UsesDayOfWeek { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static SequenceResetPolicy FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid sequence reset policy '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
