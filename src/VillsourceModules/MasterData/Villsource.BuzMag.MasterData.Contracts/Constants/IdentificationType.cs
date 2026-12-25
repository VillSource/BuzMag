using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class IdentificationType
{
    public static readonly IdentificationType NationalId = new("NATIONAL_ID", "National ID Card", 1);
    public static readonly IdentificationType Passport = new("PASSPORT", "Passport", 2);
    public static readonly IdentificationType TaxId = new("TAX_ID", "Personal Tax ID", 3);
    public static readonly IdentificationType WorkPermit = new("WORK_PERMIT", "Work Permit", 4);
    public static readonly IdentificationType Visa = new("VISA", "Visa", 5);
    public static readonly IdentificationType DriverLicense = new("DRIVER_LICENSE", "Driver License", 6);
    public static readonly IdentificationType ProfessionalLicense = new("PROFESSIONAL_LICENSE", "Professional License", 7);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static IdentificationType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid identification type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
