using System.Net;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;
using Villsource.BuzMag.MasterData.Contracts.v1.Holidays;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Domain.Assignments;
using Villsource.BuzMag.TimeAttendance.Domain.Roster;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;
using Villsource.BuzMag.TimeAttendance.Domain.Shifts;

namespace Villsource.BuzMag.TimeAttendance.Services;

public interface IEffectiveScheduleResolver
{
    Task<string?> ResolveHolidayCalendarRefIdAsync(
        string employeeRefId,
        DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EffectiveDayScheduleDto>> ResolveScheduleAsync(
        string employeeRefId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default);
}

public sealed class EffectiveScheduleResolver(
    TimeAttendanceDbContext dbContext,
    IPeopleDirectoryService peopleDirectory,
    ISender sender) : IEffectiveScheduleResolver
{
    public const int MaxRangeDays = 731;

    public async Task<string?> ResolveHolidayCalendarRefIdAsync(
        string employeeRefId,
        DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(employeeRefId))
        {
            return null;
        }

        string trimmedEmployeeRefId = employeeRefId.Trim();
        DateOnly targetDate = asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        string? overrideCalendarRefId = await dbContext.EmployeeScheduleAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == trimmedEmployeeRefId
                && x.EffectiveFrom <= targetDate
                && (x.EffectiveTo == null || targetDate <= x.EffectiveTo))
            .OrderByDescending(x => x.EffectiveFrom)
            .Select(x => x.HolidayCalendarOverrideRefId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(overrideCalendarRefId))
        {
            return overrideCalendarRefId;
        }

        DateTimeOffset? asOfUtc = asOfDate.HasValue
            ? new DateTimeOffset(asOfDate.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero)
            : null;

        return await ResolveOrganizationFallbackCalendarRefIdAsync(trimmedEmployeeRefId, asOfUtc, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<EffectiveDayScheduleDto>> ResolveScheduleAsync(
        string employeeRefId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        ValidateRange(employeeRefId, fromDate, toDate);
        string trimmedEmployeeRefId = employeeRefId.Trim();

        // 1. Batch-fetch all active assignments overlapping [fromDate, toDate].
        List<EmployeeScheduleAssignment> assignments = await dbContext.EmployeeScheduleAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == trimmedEmployeeRefId
                && x.EffectiveFrom <= toDate
                && (x.EffectiveTo == null || x.EffectiveTo >= fromDate))
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // 2. Batch-fetch all published roster entries in [fromDate, toDate] (Draft entries are ignored).
        List<ShiftRosterEntry> publishedRosterEntries = await dbContext.ShiftRosterEntries
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == trimmedEmployeeRefId
                && x.WorkDate >= fromDate
                && x.WorkDate <= toDate
                && x.Status == RosterStatus.Published)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        Dictionary<DateOnly, ShiftRosterEntry> rosterByDate = publishedRosterEntries
            .ToDictionary(x => x.WorkDate);

        // 3. Batch-fetch referenced schedule templates (with pattern days) and all referenced shift definitions.
        Guid[] templateIds = assignments
            .Select(x => x.WorkScheduleTemplateId)
            .Distinct()
            .ToArray();

        Dictionary<Guid, WorkScheduleTemplate> templates = templateIds.Length == 0
            ? []
            : await dbContext.WorkScheduleTemplates
                .AsNoTracking()
                .Include(x => x.PatternDays)
                .Where(x => templateIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken)
                .ConfigureAwait(false);

        Dictionary<Guid, Dictionary<int, WorkSchedulePatternDay>> patternDaysByTemplate = BuildPatternDayLookup(templates);
        Dictionary<Guid, ShiftDefinition> shifts = await LoadReferencedShiftsAsync(
            templates.Values,
            publishedRosterEntries,
            cancellationToken).ConfigureAwait(false);

        // 4. Resolve organization fallback holiday calendar once when any day lacks an assignment override.
        int totalDays = toDate.DayNumber - fromDate.DayNumber + 1;
        string? orgFallbackHolidayCalendarRefId = null;
        if (RequiresOrganizationHolidayFallback(assignments, fromDate, totalDays))
        {
            var asOfUtc = new DateTimeOffset(toDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
            orgFallbackHolidayCalendarRefId = await ResolveOrganizationFallbackCalendarRefIdAsync(
                trimmedEmployeeRefId,
                asOfUtc,
                cancellationToken).ConfigureAwait(false);
        }

        // 5. Batch-fetch holidays once per distinct non-null holiday calendar RefId.
        Dictionary<(string CalendarRefId, DateOnly Date), HolidayEntryDto> holidaysByCalendarAndDate =
            await LoadHolidaysByCalendarAndDateAsync(
                assignments,
                orgFallbackHolidayCalendarRefId,
                fromDate,
                toDate,
                cancellationToken).ConfigureAwait(false);

        var results = new List<EffectiveDayScheduleDto>(totalDays);
        for (int offset = 0; offset < totalDays; offset++)
        {
            DateOnly date = DateOnly.FromDayNumber(fromDate.DayNumber + offset);
            EmployeeScheduleAssignment? assignment = FindActiveAssignment(assignments, date);
            string? effectiveCalendarRefId = assignment?.HolidayCalendarOverrideRefId ?? orgFallbackHolidayCalendarRefId;

            HolidayEntryDto? holiday = !string.IsNullOrWhiteSpace(effectiveCalendarRefId)
                && holidaysByCalendarAndDate.TryGetValue((effectiveCalendarRefId, date), out HolidayEntryDto? foundHoliday)
                ? foundHoliday
                : null;

            bool isHoliday = holiday is not null;
            string? holidayName = holiday?.Name;

            if (rosterByDate.TryGetValue(date, out ShiftRosterEntry? rosterEntry))
            {
                results.Add(ResolveFromRoster(date, rosterEntry, shifts, isHoliday, holidayName));
                continue;
            }

            if (assignment is null)
            {
                results.Add(CreateNoShiftDay(
                    date,
                    EffectiveDayType.Unscheduled,
                    isHoliday,
                    holidayName,
                    ScheduleResolutionSource.None));
                continue;
            }

            if (!templates.TryGetValue(assignment.WorkScheduleTemplateId, out WorkScheduleTemplate? template))
            {
                throw new NotFoundException(
                    $"Work schedule template '{assignment.WorkScheduleTemplateId}' was not found.");
            }

            Dictionary<int, WorkSchedulePatternDay> patternDays = patternDaysByTemplate[template.Id];
            results.Add(ResolveFromAssignment(
                date,
                assignment,
                template,
                patternDays,
                shifts,
                isHoliday,
                holidayName));
        }

        return results;
    }

    private async Task<string?> ResolveOrganizationFallbackCalendarRefIdAsync(
        string employeeRefId,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        WorkerScheduleContextDto? worker = await peopleDirectory
            .GetWorkerScheduleContextByRefIdAsync(employeeRefId, asOfUtc, cancellationToken)
            .ConfigureAwait(false);

        if (worker is null || string.IsNullOrWhiteSpace(worker.LegalEntityRefId))
        {
            return null;
        }

        OrganizationHolidayCalendarDto? orgCalendar = await sender
            .Send(
                new ResolveOrganizationHolidayCalendarQuery(worker.LegalEntityRefId, worker.WorkLocationTaxBranchRefId),
                cancellationToken)
            .ConfigureAwait(false);

        return orgCalendar?.EffectiveHolidayCalendarRefId;
    }

    private async Task<Dictionary<Guid, ShiftDefinition>> LoadReferencedShiftsAsync(
        IEnumerable<WorkScheduleTemplate> templates,
        IEnumerable<ShiftRosterEntry> publishedRosterEntries,
        CancellationToken cancellationToken)
    {
        var shiftIds = new HashSet<Guid>(
            templates
                .SelectMany(t => t.PatternDays)
                .Where(d => !d.IsDeleted && d.ShiftDefinitionId.HasValue)
                .Select(d => d.ShiftDefinitionId!.Value));

        shiftIds.UnionWith(
            publishedRosterEntries
                .Where(e => e.ShiftDefinitionId.HasValue)
                .Select(e => e.ShiftDefinitionId!.Value));

        if (shiftIds.Count == 0)
        {
            return [];
        }

        return await dbContext.ShiftDefinitions
            .AsNoTracking()
            .Where(s => shiftIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<Dictionary<(string CalendarRefId, DateOnly Date), HolidayEntryDto>> LoadHolidaysByCalendarAndDateAsync(
        IEnumerable<EmployeeScheduleAssignment> assignments,
        string? orgFallbackHolidayCalendarRefId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        var calendarRefIds = new HashSet<string>(
            assignments
                .Where(a => !string.IsNullOrWhiteSpace(a.HolidayCalendarOverrideRefId))
                .Select(a => a.HolidayCalendarOverrideRefId!),
            StringComparer.Ordinal);

        if (!string.IsNullOrWhiteSpace(orgFallbackHolidayCalendarRefId))
        {
            calendarRefIds.Add(orgFallbackHolidayCalendarRefId);
        }

        var lookup = new Dictionary<(string CalendarRefId, DateOnly Date), HolidayEntryDto>();
        foreach (string calendarRefId in calendarRefIds)
        {
            IReadOnlyList<HolidayEntryDto> holidays = await sender
                .Send(new GetHolidaysInRangeQuery(calendarRefId, fromDate, toDate), cancellationToken)
                .ConfigureAwait(false);

            foreach (HolidayEntryDto holiday in holidays)
            {
                lookup.TryAdd((calendarRefId, holiday.HolidayDate), holiday);
            }
        }

        return lookup;
    }

    private static void ValidateRange(string employeeRefId, DateOnly fromDate, DateOnly toDate)
    {
        if (string.IsNullOrWhiteSpace(employeeRefId))
        {
            throw new CustomException("EmployeeRefId is required.", [], HttpStatusCode.BadRequest);
        }

        if (fromDate > toDate)
        {
            throw new CustomException("FromDate must be less than or equal to ToDate.", [], HttpStatusCode.BadRequest);
        }

        if ((toDate.DayNumber - fromDate.DayNumber) >= MaxRangeDays)
        {
            throw new CustomException($"Date range must not exceed {MaxRangeDays} days.", [], HttpStatusCode.BadRequest);
        }
    }

    private static Dictionary<Guid, Dictionary<int, WorkSchedulePatternDay>> BuildPatternDayLookup(
        Dictionary<Guid, WorkScheduleTemplate> templates)
    {
        var lookup = new Dictionary<Guid, Dictionary<int, WorkSchedulePatternDay>>(templates.Count);
        foreach (WorkScheduleTemplate template in templates.Values)
        {
            lookup[template.Id] = template.PatternDays
                .Where(d => !d.IsDeleted)
                .ToDictionary(d => d.DayIndex);
        }

        return lookup;
    }

    private static bool RequiresOrganizationHolidayFallback(
        IReadOnlyList<EmployeeScheduleAssignment> assignments,
        DateOnly fromDate,
        int totalDays)
    {
        for (int offset = 0; offset < totalDays; offset++)
        {
            DateOnly date = DateOnly.FromDayNumber(fromDate.DayNumber + offset);
            EmployeeScheduleAssignment? active = FindActiveAssignment(assignments, date);
            if (string.IsNullOrWhiteSpace(active?.HolidayCalendarOverrideRefId))
            {
                return true;
            }
        }

        return false;
    }

    private static EmployeeScheduleAssignment? FindActiveAssignment(
        IReadOnlyList<EmployeeScheduleAssignment> assignments,
        DateOnly date)
    {
        for (int i = 0; i < assignments.Count; i++)
        {
            EmployeeScheduleAssignment assignment = assignments[i];
            if (assignment.EffectiveFrom <= date && (assignment.EffectiveTo is null || date <= assignment.EffectiveTo.Value))
            {
                return assignment;
            }
        }

        return null;
    }

    private static EffectiveDayScheduleDto ResolveFromRoster(
        DateOnly date,
        ShiftRosterEntry rosterEntry,
        Dictionary<Guid, ShiftDefinition> shifts,
        bool isHoliday,
        string? holidayName)
    {
        if (rosterEntry.EntryType == RosterEntryType.WorkingShift)
        {
            if (rosterEntry.ShiftDefinitionId is null || rosterEntry.ShiftDefinitionId == Guid.Empty)
            {
                throw new CustomException(
                    $"Published roster entry '{rosterEntry.Id}' is WORKING_SHIFT but has no ShiftDefinitionId.",
                    [],
                    HttpStatusCode.UnprocessableEntity);
            }

            ShiftDefinition shift = GetRequiredShift(shifts, rosterEntry.ShiftDefinitionId.Value);
            return new EffectiveDayScheduleDto(
                Date: date,
                DayType: (isHoliday ? EffectiveDayType.HolidayWorkingDay : EffectiveDayType.WorkingDay).Key,
                ShiftDefinitionRefId: shift.ReferenceId,
                StartTime: shift.StartTime,
                EndTime: shift.EndTime,
                FirstHalfEndTime: shift.FirstHalfEndTime,
                SecondHalfStartTime: shift.SecondHalfStartTime,
                CrossesMidnight: shift.CrossesMidnight,
                ExpectedWorkMinutes: shift.ExpectedWorkMinutes,
                IsPublicHoliday: isHoliday,
                HolidayName: holidayName,
                ResolutionSource: ScheduleResolutionSource.Roster.Key);
        }

        if (rosterEntry.EntryType == RosterEntryType.WeeklyOff)
        {
            return CreateNoShiftDay(
                date,
                EffectiveDayType.WeeklyOff,
                isHoliday,
                holidayName,
                ScheduleResolutionSource.Roster);
        }

        if (rosterEntry.EntryType == RosterEntryType.HolidayOff)
        {
            return CreateNoShiftDay(
                date,
                EffectiveDayType.PublicHolidayOff,
                isPublicHoliday: true,
                holidayName,
                ScheduleResolutionSource.Roster);
        }

        throw new CustomException(
            $"Unsupported roster entry type '{rosterEntry.EntryType.Key}'.",
            [],
            HttpStatusCode.UnprocessableEntity);
    }

    private static EffectiveDayScheduleDto ResolveFromAssignment(
        DateOnly date,
        EmployeeScheduleAssignment assignment,
        WorkScheduleTemplate template,
        Dictionary<int, WorkSchedulePatternDay> patternDays,
        Dictionary<Guid, ShiftDefinition> shifts,
        bool isHoliday,
        string? holidayName)
    {
        if (template.ScheduleMode == ScheduleMode.RosterOnly)
        {
            if (isHoliday && template.HolidayBehavior == HolidayBehavior.AutoOff)
            {
                return CreateNoShiftDay(
                    date,
                    EffectiveDayType.PublicHolidayOff,
                    isPublicHoliday: true,
                    holidayName,
                    ScheduleResolutionSource.HolidayRule);
            }

            return CreateNoShiftDay(
                date,
                EffectiveDayType.Unscheduled,
                isHoliday,
                holidayName,
                ScheduleResolutionSource.None);
        }

        int dayIndex = ComputePatternDayIndex(date, assignment, template);
        if (!patternDays.TryGetValue(dayIndex, out WorkSchedulePatternDay? patternDay)
            || patternDay.IsWeeklyOff
            || patternDay.ShiftDefinitionId is null)
        {
            return CreateNoShiftDay(
                date,
                EffectiveDayType.WeeklyOff,
                isHoliday,
                holidayName,
                ScheduleResolutionSource.SchedulePattern);
        }

        ShiftDefinition shift = GetRequiredShift(shifts, patternDay.ShiftDefinitionId.Value);

        if (!isHoliday)
        {
            return new EffectiveDayScheduleDto(
                Date: date,
                DayType: EffectiveDayType.WorkingDay.Key,
                ShiftDefinitionRefId: shift.ReferenceId,
                StartTime: shift.StartTime,
                EndTime: shift.EndTime,
                FirstHalfEndTime: shift.FirstHalfEndTime,
                SecondHalfStartTime: shift.SecondHalfStartTime,
                CrossesMidnight: shift.CrossesMidnight,
                ExpectedWorkMinutes: shift.ExpectedWorkMinutes,
                IsPublicHoliday: false,
                HolidayName: null,
                ResolutionSource: ScheduleResolutionSource.SchedulePattern.Key);
        }

        if (template.HolidayBehavior == HolidayBehavior.AutoOff)
        {
            return CreateNoShiftDay(
                date,
                EffectiveDayType.PublicHolidayOff,
                isPublicHoliday: true,
                holidayName,
                ScheduleResolutionSource.HolidayRule);
        }

        if (template.HolidayBehavior == HolidayBehavior.WorkAsScheduled)
        {
            return new EffectiveDayScheduleDto(
                Date: date,
                DayType: EffectiveDayType.HolidayWorkingDay.Key,
                ShiftDefinitionRefId: shift.ReferenceId,
                StartTime: shift.StartTime,
                EndTime: shift.EndTime,
                FirstHalfEndTime: shift.FirstHalfEndTime,
                SecondHalfStartTime: shift.SecondHalfStartTime,
                CrossesMidnight: shift.CrossesMidnight,
                ExpectedWorkMinutes: shift.ExpectedWorkMinutes,
                IsPublicHoliday: true,
                HolidayName: holidayName,
                ResolutionSource: ScheduleResolutionSource.HolidayRule.Key);
        }

        if (template.HolidayBehavior == HolidayBehavior.HalfDay)
        {
            return new EffectiveDayScheduleDto(
                Date: date,
                DayType: EffectiveDayType.HolidayWorkingDay.Key,
                ShiftDefinitionRefId: shift.ReferenceId,
                StartTime: shift.StartTime,
                EndTime: shift.FirstHalfEndTime ?? shift.EndTime,
                FirstHalfEndTime: shift.FirstHalfEndTime,
                SecondHalfStartTime: shift.SecondHalfStartTime,
                CrossesMidnight: shift.CrossesMidnight,
                ExpectedWorkMinutes: shift.ExpectedWorkMinutes / 2,
                IsPublicHoliday: true,
                HolidayName: holidayName,
                ResolutionSource: ScheduleResolutionSource.HolidayRule.Key);
        }

        throw new CustomException(
            $"Unsupported holiday behavior '{template.HolidayBehavior.Key}'.",
            [],
            HttpStatusCode.UnprocessableEntity);
    }

    private static int ComputePatternDayIndex(
        DateOnly date,
        EmployeeScheduleAssignment assignment,
        WorkScheduleTemplate template)
    {
        if (template.ScheduleMode == ScheduleMode.FixedWeekly)
        {
            return (int)date.DayOfWeek;
        }

        if (template.ScheduleMode == ScheduleMode.RotatingCycle)
        {
            if (assignment.CycleAnchorDate is null)
            {
                throw new CustomException(
                    $"CycleAnchorDate is required for ROTATING_CYCLE assignment '{assignment.Id}'.",
                    [],
                    HttpStatusCode.UnprocessableEntity);
            }

            if (template.CycleLengthDays is null || template.CycleLengthDays.Value < 1)
            {
                throw new CustomException(
                    $"CycleLengthDays must be at least 1 for ROTATING_CYCLE template '{template.Id}'.",
                    [],
                    HttpStatusCode.UnprocessableEntity);
            }

            int anchorDayNumber = assignment.CycleAnchorDate.Value.DayNumber;
            int cycleLength = template.CycleLengthDays.Value;
            return (((date.DayNumber - anchorDayNumber) % cycleLength) + cycleLength) % cycleLength + 1;
        }

        throw new CustomException(
            $"Unsupported schedule mode '{template.ScheduleMode.Key}'.",
            [],
            HttpStatusCode.UnprocessableEntity);
    }

    private static ShiftDefinition GetRequiredShift(
        Dictionary<Guid, ShiftDefinition> shifts,
        Guid shiftDefinitionId)
    {
        if (!shifts.TryGetValue(shiftDefinitionId, out ShiftDefinition? shift))
        {
            throw new NotFoundException($"Shift definition '{shiftDefinitionId}' was not found.");
        }

        return shift;
    }

    private static EffectiveDayScheduleDto CreateNoShiftDay(
        DateOnly date,
        EffectiveDayType dayType,
        bool isPublicHoliday,
        string? holidayName,
        ScheduleResolutionSource resolutionSource) =>
        new(
            Date: date,
            DayType: dayType.Key,
            ShiftDefinitionRefId: null,
            StartTime: null,
            EndTime: null,
            FirstHalfEndTime: null,
            SecondHalfStartTime: null,
            CrossesMidnight: false,
            ExpectedWorkMinutes: 0,
            IsPublicHoliday: isPublicHoliday,
            HolidayName: holidayName,
            ResolutionSource: resolutionSource.Key);
}
