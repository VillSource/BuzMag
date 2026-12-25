using Mediator;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.EnumOptions;

public sealed record GetScheduleModeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetHolidayBehaviorEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetRosterEntryTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetRosterStatusEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetEffectiveDayTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetScheduleResolutionSourceEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;
