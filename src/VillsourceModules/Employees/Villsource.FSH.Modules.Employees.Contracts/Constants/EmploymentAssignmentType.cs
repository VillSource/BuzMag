using Thinktecture;

namespace Villsource.FSH.Modules.Employees.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class EmploymentAssignmentType
{
    public static readonly EmploymentAssignmentType Primary = new(
        key: "PRIMARY",
        displayName: "Primary",
        sortOrder: 1,
        consumesHeadcount: true);

    public static readonly EmploymentAssignmentType Secondary = new(
        key: "SECONDARY",
        displayName: "Secondary",
        sortOrder: 2,
        consumesHeadcount: true);

    public static readonly EmploymentAssignmentType Acting = new(
        key: "ACTING",
        displayName: "Acting",
        sortOrder: 3,
        consumesHeadcount: false);

    public static readonly EmploymentAssignmentType Secondment = new(
        key: "SECONDMENT",
        displayName: "Secondment",
        sortOrder: 4,
        consumesHeadcount: true);

    public string DisplayName { get; }
    public int SortOrder { get; }
    public bool ConsumesHeadcount { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static EmploymentAssignmentType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid employment assignment type '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
