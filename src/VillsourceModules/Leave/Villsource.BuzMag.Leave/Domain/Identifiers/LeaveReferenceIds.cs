using Villsource.Tool.UniqueKey;
using Vogen;

namespace Villsource.BuzMag.Leave.Domain.Identifiers;

[ValueObject<string>]
public readonly partial struct LeaveTypeRefId
{
    public static LeaveTypeRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeaveTypeRefId));
}

[ValueObject<string>]
public readonly partial struct LeavePolicyRefId
{
    public static LeavePolicyRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeavePolicyRefId));
}

[ValueObject<string>]
public readonly partial struct LeaveBalanceRefId
{
    public static LeaveBalanceRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeaveBalanceRefId));
}

[ValueObject<string>]
public readonly partial struct LeaveLedgerEntryRefId
{
    public static LeaveLedgerEntryRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeaveLedgerEntryRefId));
}

[ValueObject<string>]
public readonly partial struct LeaveRequestRefId
{
    public static LeaveRequestRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeaveRequestRefId));
}

[ValueObject<string>]
public readonly partial struct LeaveWorkflowBindingRefId
{
    public static LeaveWorkflowBindingRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeaveWorkflowBindingRefId));
}

[ValueObject<string>]
public readonly partial struct LeaveWorkflowExecutionRefId
{
    public static LeaveWorkflowExecutionRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateEntityRefId(value, nameof(LeaveWorkflowExecutionRefId));
}

[ValueObject<string>]
public readonly partial struct EmployeeRefId
{
    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateExternalRefId(value, nameof(EmployeeRefId));
}

[ValueObject<string>]
public readonly partial struct BranchRefId
{
    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateExternalRefId(value, nameof(BranchRefId));
}

[ValueObject<string>]
public readonly partial struct ShiftDefinitionRefId
{
    private static string NormalizeInput(string input) => LeaveIdValidation.NormalizeTrimmed(input);

    private static Validation Validate(string value) => LeaveIdValidation.ValidateExternalRefId(value, nameof(ShiftDefinitionRefId));
}
