using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class HolidayType
{
    public static readonly HolidayType National = new("NATIONAL", "National Holiday", "Official public holiday observed nationwide.", 1);
    public static readonly HolidayType Religious = new("RELIGIOUS", "Religious Holiday", "Holiday observing a religious or cultural event.", 2);
    public static readonly HolidayType Company = new("COMPANY", "Company Holiday", "Internal holiday designated by the organization.", 3);
    public static readonly HolidayType Special = new("SPECIAL", "Special Holiday", "One-off or government-announced special public holiday.", 4);
    public static readonly HolidayType Substitute = new("SUBSTITUTE", "Substitute Holiday", "Substitute day off granted when a holiday falls on a rest day.", 5);

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static HolidayType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid holiday type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
