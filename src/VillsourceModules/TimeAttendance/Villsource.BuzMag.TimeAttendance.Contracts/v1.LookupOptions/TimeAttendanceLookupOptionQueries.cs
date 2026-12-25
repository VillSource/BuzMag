using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.LookupOptions;

public sealed record GetShiftLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    bool? IsActive = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetWorkScheduleTemplateLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? ScheduleMode = null,
    bool? IsActive = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;
