using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;

namespace Villsource.BuzMag.MasterData.Contracts.v1.Holidays;

public sealed record CreateHolidayCalendarCommand(
    string Code,
    string Name,
    string InternationalName,
    string CountryCode,
    string? Description = null,
    bool IsSystemTemplate = false,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdateHolidayCalendarCommand(
    string RefId,
    string Name,
    string InternationalName,
    string CountryCode,
    string? Description = null) : ICommand<string>;

public sealed record ActivateHolidayCalendarCommand(string RefId) : ICommand<string>;

public sealed record DeactivateHolidayCalendarCommand(string RefId) : ICommand<string>;

public sealed record DeleteHolidayCalendarCommand(string RefId) : ICommand<string>;

public sealed record GetHolidayCalendarByRefIdQuery(string RefId) : IQuery<HolidayCalendarDto>;

public sealed record GetHolidayCalendarByCodeQuery(string Code) : IQuery<HolidayCalendarDto>;

public sealed record SearchHolidayCalendarsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? CountryCode = null,
    string? Keyword = null,
    bool? IsActive = null,
    bool? IsSystemTemplate = null,
    string? Sort = null) : IQuery<PagedResponse<HolidayCalendarSummaryDto>>;

public sealed record UpsertHolidayEntryCommand(
    string HolidayCalendarRefId,
    DateOnly HolidayDate,
    string Name,
    string? InternationalName,
    string HolidayType,
    DateOnly? SubstituteForDate = null,
    bool IsPaidByDefault = true) : ICommand<string>;

public sealed record RemoveHolidayEntryCommand(
    string HolidayCalendarRefId,
    string HolidayEntryRefId) : ICommand<string>;

public sealed record GetHolidayEntriesByYearQuery(
    string HolidayCalendarRefId,
    int Year) : IQuery<IReadOnlyList<HolidayEntryDto>>;

public sealed record CloneHolidayCalendarYearCommand(
    string SourceHolidayCalendarRefId,
    int SourceYear,
    string TargetHolidayCalendarRefId,
    int TargetYear,
    bool OverwriteExisting = false) : ICommand<CloneHolidayCalendarYearResultDto>;

public sealed record GetHolidaysInRangeQuery(
    string HolidayCalendarRefId,
    DateOnly FromDate,
    DateOnly ToDate) : IQuery<IReadOnlyList<HolidayEntryDto>>;
