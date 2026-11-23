using Thinktecture;

namespace Villsource.FSH.Modules.Employees.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class ContractStatus
{
    public static readonly ContractStatus Draft = new(key: "DRAFT", displayName: "Draft", sortOrder: 1);
    public static readonly ContractStatus Active = new(key: "ACTIVE", displayName: "Active", sortOrder: 2);
    public static readonly ContractStatus Expired = new(key: "EXPIRED", displayName: "Expired", sortOrder: 3);
    public static readonly ContractStatus Renewed = new(key: "RENEWED", displayName: "Renewed", sortOrder: 4);
    public static readonly ContractStatus Terminated = new(key: "TERMINATED", displayName: "Terminated", sortOrder: 5);

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static ContractStatus FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid contract status '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}

[SmartEnum<string>]
public sealed partial class PayFrequency
{
    public static readonly PayFrequency Monthly = new(key: "MONTHLY", displayName: "Monthly", sortOrder: 1);
    public static readonly PayFrequency Biweekly = new(key: "BIWEEKLY", displayName: "Bi-Weekly", sortOrder: 2);
    public static readonly PayFrequency Weekly = new(key: "WEEKLY", displayName: "Weekly", sortOrder: 3);
    public static readonly PayFrequency Daily = new(key: "DAILY", displayName: "Daily", sortOrder: 4);
    public static readonly PayFrequency Hourly = new(key: "HOURLY", displayName: "Hourly", sortOrder: 5);

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription =>
        string.Join(", ", Items.Select(i => i.Key));

    public static PayFrequency FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();

        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException(
                $"Invalid pay frequency '{key}'. Allowed values: {AllowedKeysDescription}.",
                nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}
