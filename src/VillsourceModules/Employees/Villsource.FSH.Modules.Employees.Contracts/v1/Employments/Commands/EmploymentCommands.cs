using Mediator;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Commands;

public sealed record AssignEmploymentCommand(
    string EmployeeRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo = null,
    decimal FtePercentage = 100m,
    string? Reason = null,
    bool EndExistingPrimary = false,
    string? ContractRefId = null) : ICommand<string>;

public sealed record UpdateEmploymentCommand(
    string RefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo = null,
    decimal FtePercentage = 100m,
    string? Reason = null) : ICommand<string>;

public sealed record EndEmploymentCommand(
    string RefId,
    DateTimeOffset EffectiveTo,
    string? Reason = null) : ICommand<string>;

public sealed record SetPrimaryEmploymentCommand(string RefId) : ICommand<string>;

public sealed record MapEmploymentContractCommand(string RefId, string? ContractRefId) : ICommand<string>;

public sealed record DeleteEmploymentCommand(string RefId) : ICommand<string>;
