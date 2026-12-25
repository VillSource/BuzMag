using Thinktecture;

namespace Villsource.BuzMag.Leave.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class LeaveUnitType
{
    public static readonly LeaveUnitType FullDay = new("FULL_DAY", "Full Day", "Leave measured in full days.", 1);
    public static readonly LeaveUnitType HalfDay = new("HALF_DAY", "Half Day", "Leave measured in half days.", 2);
    public static readonly LeaveUnitType Hour = new("HOUR", "Hour", "Leave measured in hours.", 3);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static LeaveUnitType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid leave unit type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class LeaveDayPortion
{
    public static readonly LeaveDayPortion FullDay = new("FULL_DAY", "Full Day", "Full working day leave portion.", 1);
    public static readonly LeaveDayPortion FirstHalf = new("FIRST_HALF", "First Half", "First half of the working day.", 2);
    public static readonly LeaveDayPortion SecondHalf = new("SECOND_HALF", "Second Half", "Second half of the working day.", 3);
    public static readonly LeaveDayPortion Hours = new("HOURS", "Hours", "Specific number of hours on a working day.", 4);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static LeaveDayPortion FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid leave day portion '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class AccrualType
{
    public static readonly AccrualType UpfrontYearly = new("UPFRONT_YEARLY", "Upfront Yearly", "Full annual entitlement granted at the start of the policy year.", 1);
    public static readonly AccrualType MonthlyProrated = new("MONTHLY_PRORATED", "Monthly Prorated", "Entitlement accrued monthly over the policy year.", 2);
    public static readonly AccrualType EarnedByEvent = new("EARNED_BY_EVENT", "Earned by Event", "Entitlement earned dynamically from qualifying events (e.g., comp-off).", 3);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static AccrualType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid accrual type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class LeaveLedgerTransactionType
{
    public static readonly LeaveLedgerTransactionType Accrual = new("ACCRUAL", "Accrual", "Periodic or initial leave entitlement accrual.", 1);
    public static readonly LeaveLedgerTransactionType CarryOver = new("CARRY_OVER", "Carry Over", "Leave balance carried over from the previous policy year.", 2);
    public static readonly LeaveLedgerTransactionType Reserve = new("RESERVE", "Reserve", "Pending reservation placed when a leave request is submitted.", 3);
    public static readonly LeaveLedgerTransactionType Commit = new("COMMIT", "Commit", "Reservation committed to used balance upon approval.", 4);
    public static readonly LeaveLedgerTransactionType Release = new("RELEASE", "Release", "Pending reservation released upon rejection, return, or cancellation.", 5);
    public static readonly LeaveLedgerTransactionType CompOffGrant = new("COMP_OFF_GRANT", "Comp-Off Grant", "Compensatory leave granted from confirmed holiday work.", 6);
    public static readonly LeaveLedgerTransactionType Adjust = new("ADJUST", "Adjust", "Manual adjustment to leave balance.", 7);
    public static readonly LeaveLedgerTransactionType Expire = new("EXPIRE", "Expire", "Carried-over or accrued leave balance expired.", 8);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static LeaveLedgerTransactionType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid leave ledger transaction type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class LeaveRequestStatus
{
    public static readonly LeaveRequestStatus Draft = new("DRAFT", "Draft", "Draft leave request not yet submitted.", 1);
    public static readonly LeaveRequestStatus Submitted = new("SUBMITTED", "Submitted", "Leave request submitted and awaiting workflow decision.", 2);
    public static readonly LeaveRequestStatus Approved = new("APPROVED", "Approved", "Leave request approved.", 3);
    public static readonly LeaveRequestStatus Rejected = new("REJECTED", "Rejected", "Leave request rejected.", 4);
    public static readonly LeaveRequestStatus Cancelled = new("CANCELLED", "Cancelled", "Leave request cancelled.", 5);
    public static readonly LeaveRequestStatus Returned = new("RETURNED", "Returned", "Leave request returned for revision.", 6);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static LeaveRequestStatus FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid leave request status '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class WorkflowDispatchStatus
{
    public static readonly WorkflowDispatchStatus Pending = new("PENDING", "Pending", "Workflow dispatch is pending execution.", 1);
    public static readonly WorkflowDispatchStatus Dispatched = new("DISPATCHED", "Dispatched", "Workflow instance was successfully dispatched.", 2);
    public static readonly WorkflowDispatchStatus Failed = new("FAILED", "Failed", "Workflow dispatch failed.", 3);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static WorkflowDispatchStatus FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid workflow dispatch status '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}
