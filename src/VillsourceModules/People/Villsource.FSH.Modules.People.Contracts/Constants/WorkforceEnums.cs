using Thinktecture;

namespace Villsource.FSH.Modules.People.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class WorkerType
{
    public static readonly WorkerType Employee = new("EMPLOYEE", "Employee", 1);
    public static readonly WorkerType Contractor = new("CONTRACTOR", "Contractor / Contingent Worker", 2);
    public static readonly WorkerType Intern = new("INTERN", "Intern / Trainee", 3);
    public static readonly WorkerType Advisor = new("ADVISOR", "Advisor / Committee Member", 4);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static WorkerType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid worker type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class EngagementCategory
{
    public static readonly EngagementCategory FullTime = new("FULL_TIME", "Full-Time", 1);
    public static readonly EngagementCategory PartTime = new("PART_TIME", "Part-Time", 2);
    public static readonly EngagementCategory FixedTerm = new("FIXED_TERM", "Fixed-Term", 3);
    public static readonly EngagementCategory AgencyOutsource = new("AGENCY_OUTSOURCE", "Agency / Outsource", 4);
    public static readonly EngagementCategory Seasonal = new("SEASONAL", "Seasonal / Casual", 5);
    public static readonly EngagementCategory Consulting = new("CONSULTING", "Independent Consulting", 6);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static EngagementCategory FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid engagement category '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class WorkRelationshipStatus
{
    public static readonly WorkRelationshipStatus PendingHire = new("PENDING_HIRE", "Pending Hire", 1);
    public static readonly WorkRelationshipStatus Probation = new("PROBATION", "Probation", 2);
    public static readonly WorkRelationshipStatus Active = new("ACTIVE", "Active", 3);
    public static readonly WorkRelationshipStatus LeaveOfAbsence = new("LEAVE_OF_ABSENCE", "Leave of Absence", 4);
    public static readonly WorkRelationshipStatus Suspended = new("SUSPENDED", "Suspended", 5);
    public static readonly WorkRelationshipStatus Terminated = new("TERMINATED", "Terminated", 6);
    public static readonly WorkRelationshipStatus CancelledHire = new("CANCELLED_HIRE", "Cancelled Pre-Hire", 7);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public bool IsOperational => this == Probation || this == Active;

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static WorkRelationshipStatus FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid work relationship status '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class PositionAssignmentType
{
    public static readonly PositionAssignmentType Primary = new("PRIMARY", "Primary Seat", 1);
    public static readonly PositionAssignmentType Secondary = new("SECONDARY", "Secondary / Concurrent Seat", 2);
    public static readonly PositionAssignmentType Acting = new("ACTING", "Acting / Interim", 3);
    public static readonly PositionAssignmentType Secondment = new("SECONDMENT", "Secondment", 4);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public bool ConsumesHeadcountByDefault => this != Acting;

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static PositionAssignmentType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid position assignment type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}
