namespace Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;

public sealed record HolidayEntryDto(
    string RefId,
    string HolidayCalendarRefId,
    DateOnly HolidayDate,
    int Year,
    string Name,
    string InternationalName,
    string HolidayType,
    DateOnly? SubstituteForDate,
    bool IsPaidByDefault);

public sealed record HolidayCalendarSummaryDto(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    string CountryCode,
    string? Description,
    bool IsSystemTemplate,
    bool IsActive);

public sealed record HolidayCalendarDto(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    string CountryCode,
    string? Description,
    bool IsSystemTemplate,
    bool IsActive,
    IReadOnlyList<HolidayEntryDto> Entries);

public sealed record CloneHolidayCalendarYearResultDto(
    int CopiedCount,
    int SkippedCount,
    int OverwrittenCount);
