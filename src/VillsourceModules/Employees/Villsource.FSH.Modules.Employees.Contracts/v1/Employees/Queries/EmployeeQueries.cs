using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Dtos;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Queries;

public sealed record SearchEmployeesQuery : IPagedQuery, IQuery<PagedResponse<EmployeeSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? OrgUnitRefId { get; set; }
    public string? PositionRefId { get; set; }
    public string? Status { get; set; }
    public string? EmploymentType { get; set; }
    public bool? HasUserAccount { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetEmployeeLookupsQuery(
    string? LegalEntityRefId = null,
    string? OrgUnitRefId = null,
    string? Keyword = null,
    bool ActiveOnly = true) : IQuery<IReadOnlyList<EmployeeLookupDto>>;

public sealed record GetEmployeeByRefIdQuery(string RefId) : IQuery<EmployeeDetailDto>;

public sealed record GetEmployeeByUserIdQuery(string UserId) : IQuery<EmployeeDetailDto>;

public sealed record GetMyEmployeeProfileQuery : IQuery<EmployeeDetailDto>;
