using Vogen;

namespace Villsource.BuzMag.Leave.Domain.ValueObjects;

[ValueObject<string>]
public readonly partial struct LeaveCode
{
    private static string NormalizeInput(string input) =>
        input?.Trim().ToUpperInvariant() ?? string.Empty;

    private static Validation Validate(string value) =>
        LeaveScalarValidation.ValidateRequiredString(value, LeaveRules.MaxCodeLength, nameof(LeaveCode));
}

[ValueObject<string>]
public readonly partial struct LeaveRequestNo
{
    public static LeaveRequestNo Generate(DateOnly startDate) =>
        From($"LV-{startDate:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}");

    private static string NormalizeInput(string input) => input?.Trim() ?? string.Empty;

    private static Validation Validate(string value) =>
        LeaveScalarValidation.ValidateRequiredString(value, LeaveRules.MaxRequestNoLength, nameof(LeaveRequestNo));
}

[ValueObject<int>]
public readonly partial struct PolicyYear
{
    public const int MinYear = 2000;
    public const int MaxYear = 2100;

    public static PolicyYear FromDate(DateOnly date) => From(date.Year);

    private static Validation Validate(int value) =>
        value is < MinYear or > MaxYear
            ? Validation.Invalid($"{nameof(PolicyYear)} must be between {MinYear} and {MaxYear}.")
            : Validation.Ok;
}

[ValueObject<decimal>]
public readonly partial struct LeaveUnits
{
    public static LeaveUnits Zero => From(0m);

    public bool IsPositive => Value > 0m;

    public LeaveUnits Add(LeaveUnits other) => From(Value + other.Value);

    public LeaveUnits SubtractClamped(LeaveUnits other) => From(Math.Max(0m, Value - other.Value));

    public SignedLeaveUnits ToSigned() => SignedLeaveUnits.From(Value);

    private static decimal NormalizeInput(decimal input) =>
        decimal.Round(input, 4, MidpointRounding.AwayFromZero);

    private static Validation Validate(decimal value) =>
        value < 0m
            ? Validation.Invalid($"{nameof(LeaveUnits)} cannot be negative.")
            : Validation.Ok;
}

[ValueObject<decimal>]
public readonly partial struct SignedLeaveUnits
{
    public static SignedLeaveUnits Zero => From(0m);

    public bool IsZero => Value == 0m;

    public SignedLeaveUnits Add(SignedLeaveUnits other) => From(Value + other.Value);

    public SignedLeaveUnits Add(LeaveUnits other) => From(Value + other.Value);

    private static decimal NormalizeInput(decimal input) =>
        decimal.Round(input, 4, MidpointRounding.AwayFromZero);
}

[ValueObject<decimal>]
public readonly partial struct RequestedHours
{
    public const decimal MaxHoursPerDay = 24m;

    public LeaveUnits ToLeaveUnits() => LeaveUnits.From(Value);

    private static decimal NormalizeInput(decimal input) =>
        decimal.Round(input, 4, MidpointRounding.AwayFromZero);

    private static Validation Validate(decimal value) =>
        value is <= 0m or > MaxHoursPerDay
            ? Validation.Invalid($"{nameof(RequestedHours)} must be greater than 0 and at most {MaxHoursPerDay}.")
            : Validation.Ok;
}

[ValueObject<int>]
public readonly partial struct TenureMonths
{
    private static Validation Validate(int value) =>
        value < 0
            ? Validation.Invalid($"{nameof(TenureMonths)} cannot be negative.")
            : Validation.Ok;
}

[ValueObject<string>]
public readonly partial struct WorkflowTriggerKey
{
    public static WorkflowTriggerKey Default => From(LeaveRules.DefaultTriggerKey);

    private static string NormalizeInput(string input) => input?.Trim() ?? string.Empty;

    private static Validation Validate(string value) =>
        LeaveScalarValidation.ValidateRequiredString(value, LeaveRules.MaxTriggerKeyLength, nameof(WorkflowTriggerKey));
}

[ValueObject<string>]
public readonly partial struct WorkflowDefinitionKey
{
    private static string NormalizeInput(string input) => input?.Trim() ?? string.Empty;

    private static Validation Validate(string value) =>
        LeaveScalarValidation.ValidateRequiredString(value, LeaveRules.MaxWorkflowDefinitionIdLength, nameof(WorkflowDefinitionKey));
}

[ValueObject<string>]
public readonly partial struct WorkflowInstanceKey
{
    private static string NormalizeInput(string input) => input?.Trim() ?? string.Empty;

    private static Validation Validate(string value) =>
        LeaveScalarValidation.ValidateRequiredString(value, LeaveRules.MaxWorkflowInstanceIdLength, nameof(WorkflowInstanceKey));
}

internal static class LeaveScalarValidation
{
    public static Validation ValidateRequiredString(string value, int maxLength, string typeName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Validation.Invalid($"{typeName} is required.");
        }

        if (value.Length > maxLength)
        {
            return Validation.Invalid($"{typeName} cannot exceed {maxLength} characters.");
        }

        return Validation.Ok;
    }
}
