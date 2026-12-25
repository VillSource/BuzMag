using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class UomDimension
{
    public static readonly UomDimension Count = new("COUNT", "Count / Discrete", "Discrete item quantities.", "pcs", 1);
    public static readonly UomDimension Weight = new("WEIGHT", "Weight / Mass", "Mass and weight measurements.", "kg", 2);
    public static readonly UomDimension Volume = new("VOLUME", "Volume / Capacity", "Liquid and cubic volume measurements.", "L", 3);
    public static readonly UomDimension Length = new("LENGTH", "Length / Distance", "Linear distance measurements.", "m", 4);
    public static readonly UomDimension Area = new("AREA", "Area / Surface", "Two-dimensional surface area measurements.", "m2", 5);
    public static readonly UomDimension Time = new("TIME", "Time / Duration", "Service hours and duration measurements.", "hr", 6);
    public static readonly UomDimension Energy = new("ENERGY", "Energy / Power", "Utility and energy consumption units.", "kWh", 7);
    public static readonly UomDimension Other = new("OTHER", "Other / Custom", "Non-standard custom unit dimension.", "unit", 8);

    public string DisplayName { get; }
    public string Description { get; }
    public string SiBaseSymbol { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static UomDimension FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid UoM dimension '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
