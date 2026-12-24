using Thinktecture;

namespace Villsource.FSH.Modules.People.Contracts.Constants;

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
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid identification type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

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
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid gender '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class TerminationCategory
{
    public static readonly TerminationCategory VoluntaryResignation = new("VOLUNTARY_RESIGNATION", "Voluntary Resignation", 1);
    public static readonly TerminationCategory MutualAgreement = new("MUTUAL_AGREEMENT", "Mutual Agreement", 2);
    public static readonly TerminationCategory ContractExpiry = new("CONTRACT_EXPIRY", "Contract / Engagement Expiry", 3);
    public static readonly TerminationCategory FailedProbation = new("FAILED_PROBATION", "Failed Probation", 4);
    public static readonly TerminationCategory Dismissal = new("DISMISSAL", "Dismissal / Cause", 5);
    public static readonly TerminationCategory Retirement = new("RETIREMENT", "Retirement", 6);
    public static readonly TerminationCategory CompanyTransfer = new("COMPANY_TRANSFER", "Inter-Company Transfer", 7);
    public static readonly TerminationCategory Deceased = new("DECEASED", "Deceased", 8);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static TerminationCategory FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid termination category '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class WorkforceActionType
{
    public static readonly WorkforceActionType PersonCreated = new("PERSON_CREATED", "Person Profile Created", 1);
    public static readonly WorkforceActionType PersonalInfoUpdated = new("PERSONAL_INFO_UPDATED", "Contact / Profile Updated", 2);
    public static readonly WorkforceActionType LegalNameChanged = new("LEGAL_NAME_CHANGED", "Legal Name Changed", 3);
    public static readonly WorkforceActionType SensitiveProfileUpdated = new("SENSITIVE_PROFILE_UPDATED", "Sensitive Profile Updated", 4);
    public static readonly WorkforceActionType IdentificationUpdated = new("IDENTIFICATION_UPDATED", "Identification Document Updated", 5);
    public static readonly WorkforceActionType EmergencyContactUpdated = new("EMERGENCY_CONTACT_UPDATED", "Emergency Contact Updated", 6);
    public static readonly WorkforceActionType UserBound = new("USER_BOUND", "Identity User Bound", 7);
    public static readonly WorkforceActionType UserUnbound = new("USER_UNBOUND", "Identity User Unbound", 8);
    public static readonly WorkforceActionType PersonStatusChanged = new("PERSON_STATUS_CHANGED", "Person Active State Changed", 9);

    public static readonly WorkforceActionType Hire = new("HIRE", "Initial Hire / Onboarding", 10);
    public static readonly WorkforceActionType Rehire = new("REHIRE", "Rehire", 11);
    public static readonly WorkforceActionType ProbationConfirmed = new("PROBATION_CONFIRMED", "Probation Confirmed", 12);
    public static readonly WorkforceActionType ProbationExtended = new("PROBATION_EXTENDED", "Probation Extended", 13);
    public static readonly WorkforceActionType TermsUpdated = new("TERMS_UPDATED", "Work Relationship Terms Updated", 14);
    public static readonly WorkforceActionType Promotion = new("PROMOTION", "Promotion", 15);
    public static readonly WorkforceActionType Transfer = new("TRANSFER", "Position / Org Unit Transfer", 16);
    public static readonly WorkforceActionType PositionAssigned = new("POSITION_ASSIGNED", "Position Assigned", 17);
    public static readonly WorkforceActionType PositionAssignmentUpdated = new("POSITION_ASSIGNMENT_UPDATED", "Position Assignment Updated", 18);
    public static readonly WorkforceActionType PositionAssignmentEnded = new("POSITION_ASSIGNMENT_ENDED", "Position Assignment Ended", 19);
    public static readonly WorkforceActionType ActingAssigned = new("ACTING_ASSIGNED", "Acting Seat Assigned", 20);
    public static readonly WorkforceActionType ActingEnded = new("ACTING_ENDED", "Acting Seat Ended", 21);
    public static readonly WorkforceActionType CostAllocationChanged = new("COST_ALLOCATION_CHANGED", "Cost Center Allocation Changed", 22);
    public static readonly WorkforceActionType LeaveStarted = new("LEAVE_STARTED", "Leave of Absence Started", 23);
    public static readonly WorkforceActionType LeaveReturned = new("LEAVE_RETURNED", "Returned from Leave of Absence", 24);
    public static readonly WorkforceActionType Suspended = new("SUSPENDED", "Suspended", 25);
    public static readonly WorkforceActionType Reinstated = new("REINSTATED", "Reinstated", 26);
    public static readonly WorkforceActionType Terminated = new("TERMINATED", "Terminated", 27);
    public static readonly WorkforceActionType PreHireCancelled = new("PRE_HIRE_CANCELLED", "Pre-Hire Cancelled", 28);
    public static readonly WorkforceActionType ScheduledActionCancelled = new("SCHEDULED_ACTION_CANCELLED", "Scheduled Action Cancelled", 29);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static WorkforceActionType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid workforce action type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class TransactionLifecycleState
{
    public static readonly TransactionLifecycleState Applied = new("APPLIED", "Applied", 1);
    public static readonly TransactionLifecycleState Scheduled = new("SCHEDULED", "Scheduled (Future-Dated)", 2);
    public static readonly TransactionLifecycleState Superseded = new("SUPERSEDED", "Superseded", 3);
    public static readonly TransactionLifecycleState Cancelled = new("CANCELLED", "Cancelled", 4);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static TransactionLifecycleState FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid transaction lifecycle state '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class TransactionSourceChannel
{
    public static readonly TransactionSourceChannel Api = new("API", "Direct API / UI", 1);
    public static readonly TransactionSourceChannel Workflow = new("WORKFLOW", "Elsa Approval Workflow", 2);
    public static readonly TransactionSourceChannel Import = new("IMPORT", "Bulk Data Import", 3);
    public static readonly TransactionSourceChannel SystemJob = new("SYSTEM_JOB", "System Effective-Date Job", 4);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static TransactionSourceChannel FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid transaction source channel '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}
