using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;

public interface ILookupOptionsQuery : IPagedQuery
{
    string? Keyword { get; }
}

public sealed record GetOrganizationUnitTypeLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetJobGradeLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetJobFamilyLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetDocumentTypeLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
}

public sealed record GetPositionLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? OrgUnitRefId { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetJobLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? JobFamilyRefId { get; set; }
    public string? JobGradeRefId { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetCostCenterLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? FunctionType { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetOrganizationUnitLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetLegalEntityLookupOptionsQuery : ILookupOptionsQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
}
