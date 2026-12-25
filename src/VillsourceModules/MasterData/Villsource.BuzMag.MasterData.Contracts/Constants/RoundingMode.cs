using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class RoundingMode
{
    public static readonly RoundingMode HalfUp = new("HALF_UP", "Half Away From Zero", "Standard commercial rounding (0.5 rounds away from zero).", MidpointRounding.AwayFromZero, "1.235 -> 1.24", 1);
    public static readonly RoundingMode HalfEven = new("HALF_EVEN", "Banker's Rounding", "Rounds midpoint values to the nearest even digit.", MidpointRounding.ToEven, "1.225 -> 1.22", 2);
    public static readonly RoundingMode Down = new("DOWN", "Round Down (Truncate)", "Always rounds toward zero.", MidpointRounding.ToZero, "1.239 -> 1.23", 3);
    public static readonly RoundingMode Up = new("UP", "Round Up (Ceiling)", "Always rounds toward positive infinity.", MidpointRounding.ToPositiveInfinity, "1.231 -> 1.24", 4);

    public string DisplayName { get; }
    public string Description { get; }
    public MidpointRounding MidpointRounding { get; }
    public string Example { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static RoundingMode FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid rounding mode '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);

    public decimal Round(decimal value, int decimals) =>
        Math.Round(value, decimals, MidpointRounding);
}
