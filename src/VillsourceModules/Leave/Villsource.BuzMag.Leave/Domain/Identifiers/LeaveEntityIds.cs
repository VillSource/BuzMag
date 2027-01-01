using Vogen;

namespace Villsource.BuzMag.Leave.Domain.Identifiers;

[ValueObject<Guid>]
public readonly partial struct LeaveTypeId
{
    public static LeaveTypeId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveTypeId));
}

[ValueObject<Guid>]
public readonly partial struct LeavePolicyId
{
    public static LeavePolicyId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeavePolicyId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveEntitlementRuleId
{
    public static LeaveEntitlementRuleId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveEntitlementRuleId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveBalanceId
{
    public static LeaveBalanceId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveBalanceId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveLedgerEntryId
{
    public static LeaveLedgerEntryId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveLedgerEntryId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveRequestId
{
    public static LeaveRequestId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveRequestId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveRequestDayId
{
    public static LeaveRequestDayId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveRequestDayId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveWorkflowBindingId
{
    public static LeaveWorkflowBindingId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveWorkflowBindingId));
}

[ValueObject<Guid>]
public readonly partial struct LeaveWorkflowExecutionId
{
    public static LeaveWorkflowExecutionId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => LeaveIdValidation.ValidateGuid(value, nameof(LeaveWorkflowExecutionId));
}
