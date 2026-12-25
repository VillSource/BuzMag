using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Contracts.v1.LookupOptions;

public sealed record GetLeaveTypeLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    bool? IsActive = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetLeavePolicyLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? LeaveTypeRefId = null,
    bool? IsActive = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;
