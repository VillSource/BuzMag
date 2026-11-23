using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Queries;

public sealed record SearchContractsQuery : IPagedQuery, IQuery<PagedResponse<ContractSummaryDto>>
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

public sealed record GetContractByRefIdQuery(string RefId) : IQuery<ContractDetailDto>;

public sealed record GetEmployeeContractsQuery(string EmployeeRefId, bool ActiveOnly = false)
    : IQuery<IReadOnlyList<ContractSummaryDto>>;

public sealed record GetEmploymentContractsQuery(string EmploymentRefId, bool ActiveOnly = false)
    : IQuery<IReadOnlyList<ContractSummaryDto>>;
