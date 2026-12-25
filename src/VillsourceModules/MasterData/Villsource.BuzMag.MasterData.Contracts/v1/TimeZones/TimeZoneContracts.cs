using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TimeZones;

namespace Villsource.BuzMag.MasterData.Contracts.v1.TimeZones;

public sealed record GetTimeZoneByCodeQuery(string Code) : IQuery<TimeZoneDto>;

public sealed record SearchTimeZonesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? CountryCode = null,
    bool? SupportsDaylightSaving = null,
    int? BaseUtcOffsetMinutes = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<TimeZoneDto>>;
