using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class RegionType
{
    public static readonly RegionType Province = new("PROVINCE", "Province / Changwat", "Top-level provincial subdivision.", 1, 1);
    public static readonly RegionType State = new("STATE", "State", "Federal state subdivision.", 1, 2);
    public static readonly RegionType Municipality = new("MUNICIPALITY", "Special Municipality", "Metropolitan or special administrative region.", 1, 3);
    public static readonly RegionType District = new("DISTRICT", "District / Amphoe", "Second-level administrative district.", 2, 4);
    public static readonly RegionType SubDistrict = new("SUB_DISTRICT", "Sub-District / Tambon", "Third-level administrative sub-district.", 3, 5);
    public static readonly RegionType Zone = new("ZONE", "Zone / Territory", "Custom sales or logistics zone.", 1, 6);

    public string DisplayName { get; }
    public string Description { get; }
    public int DefaultHierarchyLevel { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static RegionType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid region type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
