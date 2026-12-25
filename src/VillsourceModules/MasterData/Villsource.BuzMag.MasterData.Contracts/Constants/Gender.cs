using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class Gender
{
    public static readonly Gender Unspecified = new("UNSPECIFIED", "Unspecified", 1);
    public static readonly Gender Male = new("MALE", "Male", 2);
    public static readonly Gender Female = new("FEMALE", "Female", 3);
    public static readonly Gender NonBinary = new("NON_BINARY", "Non-Binary", 4);
    public static readonly Gender Other = new("OTHER", "Other", 5);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static Gender FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid gender '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
