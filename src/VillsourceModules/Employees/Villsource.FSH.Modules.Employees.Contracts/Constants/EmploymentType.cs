using Thinktecture;

namespace Villsource.FSH.Modules.Employees.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class EmploymentType
{
    public static readonly EmploymentType FullTime = new(
        key: "FULL_TIME",
        displayName: "Full-Time",
        sortOrder: 1);

    public static readonly EmploymentType PartTime = new(
        key: "PART_TIME",
        displayName: "Part-Time",
        sortOrder: 2);

    public static readonly EmploymentType Contract = new(
        key: "CONTRACT",
        displayName: "Contract",
        sortOrder: 3);

    public static readonly EmploymentType Intern = new(
        key: "INTERN",
        displayName: "Intern",
        sortOrder: 4);

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static EmploymentType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid employment type '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
