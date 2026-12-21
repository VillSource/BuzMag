using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Contracts.v1.Options;

// ── Enum Option Queries ───────────────────────────────────────────────────────

public sealed record GetWorkerTypeEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetEngagementCategoryEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetWorkRelationshipStatusEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetPositionAssignmentTypeEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetIdentificationTypeEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetGenderEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetTerminationCategoryEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
public sealed record GetWorkforceActionTypeEnumOptionsQuery(string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

// ── Lookup Option Queries ─────────────────────────────────────────────────────

public sealed record GetPersonLookupOptionsQuery : IPagedQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record GetWorkerLookupOptionsQuery : IPagedQuery, IRequest<PagedResponse<UnifiedOptionItemDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? OrgUnitRefId { get; set; }
    public string? WorkerType { get; set; }
    public bool? IsActive { get; set; }
}
