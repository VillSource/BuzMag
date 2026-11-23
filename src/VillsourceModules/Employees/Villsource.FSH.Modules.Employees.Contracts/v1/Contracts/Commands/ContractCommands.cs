using Mediator;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Commands;

public sealed record CreateContractCommand(
    string EmployeeRefId,
    string ContractNumber,
    string ContractType,
    DateTimeOffset StartDate,
    string? EmploymentRefId = null,
    DateTimeOffset? EndDate = null,
    DateTimeOffset? SignedDate = null,
    int? ProbationDays = null,
    int? NoticePeriodDays = null,
    decimal? BaseSalary = null,
    string? Currency = null,
    string? PayFrequency = null,
    string? WorkSchedule = null,
    string? WorkLocation = null,
    string? DocumentFileRefId = null,
    string? Notes = null,
    bool ActivateImmediately = true) : ICommand<string>;

public sealed record UpdateContractCommand(
    string RefId,
    string ContractNumber,
    string ContractType,
    DateTimeOffset StartDate,
    string? EmploymentRefId = null,
    DateTimeOffset? EndDate = null,
    DateTimeOffset? SignedDate = null,
    int? ProbationDays = null,
    int? NoticePeriodDays = null,
    decimal? BaseSalary = null,
    string? Currency = null,
    string? PayFrequency = null,
    string? WorkSchedule = null,
    string? WorkLocation = null,
    string? DocumentFileRefId = null,
    string? Notes = null) : ICommand<string>;

public sealed record ActivateContractCommand(string RefId, DateTimeOffset? SignedDate = null) : ICommand<string>;

public sealed record RenewContractCommand(
    string RefId,
    string NewContractNumber,
    string ContractType,
    DateTimeOffset StartDate,
    DateTimeOffset? EndDate = null,
    DateTimeOffset? SignedDate = null,
    int? ProbationDays = null,
    int? NoticePeriodDays = null,
    decimal? BaseSalary = null,
    string? Currency = null,
    string? PayFrequency = null,
    string? WorkSchedule = null,
    string? WorkLocation = null,
    string? DocumentFileRefId = null,
    string? Notes = null) : ICommand<string>;

public sealed record TerminateContractCommand(
    string RefId,
    DateTimeOffset TerminationDate,
    string? Reason = null) : ICommand<string>;

public sealed record DeleteContractCommand(string RefId) : ICommand<string>;
