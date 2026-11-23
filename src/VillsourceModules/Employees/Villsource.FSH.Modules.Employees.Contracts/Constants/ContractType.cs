using Thinktecture;

namespace Villsource.FSH.Modules.Employees.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class ContractType
{
    public static readonly ContractType Permanent = new(
        key: "PERMANENT",
        displayName: "Permanent",
        sortOrder: 1,
        requiresEndDate: false);

    public static readonly ContractType FixedTerm = new(
        key: "FIXED_TERM",
        displayName: "Fixed-Term",
        sortOrder: 2,
        requiresEndDate: true);

    public static readonly ContractType Probation = new(
        key: "PROBATION",
        displayName: "Probation",
        sortOrder: 3,
        requiresEndDate: true);

    public static readonly ContractType Contractor = new(
        key: "CONTRACTOR",
        displayName: "Contractor",
        sortOrder: 4,
        requiresEndDate: true);

    public static readonly ContractType Internship = new(
        key: "INTERNSHIP",
        displayName: "Internship",
        sortOrder: 5,
        requiresEndDate: true);

    public string DisplayName { get; }
    public int SortOrder { get; }
    public bool RequiresEndDate { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static ContractType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid contract type '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
