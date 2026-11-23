using Thinktecture;

namespace Villsource.FSH.Modules.Employees.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class EmployeeStatus
{
    public static readonly EmployeeStatus Probation = new(
        key: "PROBATION",
        displayName: "Probation",
        sortOrder: 1,
        isEmployed: true);

    public static readonly EmployeeStatus Active = new(
        key: "ACTIVE",
        displayName: "Active",
        sortOrder: 2,
        isEmployed: true);

    public static readonly EmployeeStatus OnLeave = new(
        key: "ON_LEAVE",
        displayName: "On Leave",
        sortOrder: 3,
        isEmployed: true);

    public static readonly EmployeeStatus Suspended = new(
        key: "SUSPENDED",
        displayName: "Suspended",
        sortOrder: 4,
        isEmployed: true);

    public static readonly EmployeeStatus Terminated = new(
        key: "TERMINATED",
        displayName: "Terminated",
        sortOrder: 5,
        isEmployed: false);

    public string DisplayName { get; }
    public int SortOrder { get; }
    public bool IsEmployed { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static EmployeeStatus FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid employee status '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
