using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Dtos;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Queries;

public sealed record SearchEmploymentsQuery : IPagedQuery, IQuery<PagedResponse<EmploymentSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? EmployeeRefId { get; set; }
    public string? PositionRefId { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? OrgUnitRefId { get; set; }
    public string? AssignmentType { get; set; }
    public bool? IsPrimary { get; set; }
    public bool? IsActive { get; set; }
    public DateTimeOffset? AsOfUtc { get; set; }
}

public sealed record GetEmploymentByRefIdQuery(string RefId) : IQuery<EmploymentDetailDto>;

public sealed record GetEmployeeEmploymentsQuery(
    string EmployeeRefId,
    bool ActiveOnly = false) : IQuery<IReadOnlyList<EmploymentSummaryDto>>;

public sealed record GetPositionIncumbentsQuery(
    string PositionRefId,
    bool IncludeActing = false,
    DateTimeOffset? AsOfUtc = null) : IQuery<IReadOnlyList<PositionIncumbentDto>>;
