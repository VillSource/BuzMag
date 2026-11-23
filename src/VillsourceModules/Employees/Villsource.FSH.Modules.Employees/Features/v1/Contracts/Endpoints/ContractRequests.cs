namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Endpoints;

internal sealed record CreateContractRequest(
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
    bool ActivateImmediately = true);

internal sealed record UpdateContractRequest(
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
    string? Notes = null);

internal sealed record ActivateContractRequest(DateTimeOffset? SignedDate = null);

internal sealed record RenewContractRequest(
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
    string? Notes = null);

internal sealed record TerminateContractRequest(
    DateTimeOffset TerminationDate,
    string? Reason = null);

internal sealed record SearchContractsRequest
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? EmployeeRefId { get; set; }
    public string? EmploymentRefId { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? ContractType { get; set; }
    public string? Status { get; set; }
    public bool? IsActive { get; set; }
}
