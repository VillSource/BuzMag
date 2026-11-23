using Thinktecture;

namespace Villsource.FSH.Modules.Employees.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class Gender
{
    public static readonly Gender Unspecified = new(
        key: "UNSPECIFIED",
        displayName: "Unspecified",
        sortOrder: 0);

    public static readonly Gender Male = new(
        key: "MALE",
        displayName: "Male",
        sortOrder: 1);

    public static readonly Gender Female = new(
        key: "FEMALE",
        displayName: "Female",
        sortOrder: 2);

    public static readonly Gender NonBinary = new(
        key: "NON_BINARY",
        displayName: "Non-Binary",
        sortOrder: 3);

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static Gender FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid gender '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
