using Mediator;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;

public sealed record EffectiveDayScheduleDto(
    DateOnly Date,
    string DayType,
    string? ShiftDefinitionRefId,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    TimeOnly? FirstHalfEndTime,
    TimeOnly? SecondHalfStartTime,
    bool CrossesMidnight,
    int ExpectedWorkMinutes,
    bool IsPublicHoliday,
    string? HolidayName,
    string ResolutionSource);

public sealed record ResolveEmployeeScheduleQuery(
    string EmployeeRefId,
    DateOnly FromDate,
    DateOnly ToDate) : IQuery<IReadOnlyList<EffectiveDayScheduleDto>>;

public sealed record GetEmployeeHolidayCalendarRefIdQuery(
    string EmployeeRefId,
    DateOnly? AsOfDate = null) : IQuery<string?>;
