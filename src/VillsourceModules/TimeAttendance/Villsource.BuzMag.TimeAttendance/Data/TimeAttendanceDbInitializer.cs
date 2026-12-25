using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;
using Villsource.BuzMag.TimeAttendance.Domain.Shifts;

namespace Villsource.BuzMag.TimeAttendance.Data;

public sealed partial class TimeAttendanceDbInitializer(
    TimeAttendanceDbContext dbContext,
    ILogger<TimeAttendanceDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            LogMigrationsApplied();
        }
    }

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var officeShift = await dbContext.ShiftDefinitions
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .FirstOrDefaultAsync(x => x.Code == "OFFICE-STD", cancellationToken)
            .ConfigureAwait(false);

        bool changed = false;
        if (officeShift is null)
        {
            officeShift = ShiftDefinition.Create(
                code: "OFFICE-STD",
                name: "Standard Office (09:00-18:00)",
                startTime: new TimeOnly(9, 0),
                endTime: new TimeOnly(18, 0),
                breakMinutes: 60,
                expectedWorkMinutes: 480,
                crossesMidnight: false,
                firstHalfEndTime: new TimeOnly(12, 0),
                secondHalfStartTime: new TimeOnly(13, 0),
                colorHex: "#2563EB");

            await dbContext.ShiftDefinitions.AddAsync(officeShift, cancellationToken).ConfigureAwait(false);
            changed = true;
        }

        bool templateExists = await dbContext.WorkScheduleTemplates
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .AnyAsync(x => x.Code == "MON-FRI-STD", cancellationToken)
            .ConfigureAwait(false);

        if (!templateExists)
        {
            var template = WorkScheduleTemplate.Create(
                code: "MON-FRI-STD",
                name: "Standard Monday-Friday Schedule",
                scheduleMode: ScheduleMode.FixedWeekly,
                holidayBehavior: HolidayBehavior.AutoOff);

            template.SetPatternDays(
            [
                ((int)DayOfWeek.Sunday, true, null),
                ((int)DayOfWeek.Monday, false, officeShift.Id),
                ((int)DayOfWeek.Tuesday, false, officeShift.Id),
                ((int)DayOfWeek.Wednesday, false, officeShift.Id),
                ((int)DayOfWeek.Thursday, false, officeShift.Id),
                ((int)DayOfWeek.Friday, false, officeShift.Id),
                ((int)DayOfWeek.Saturday, true, null)
            ]);

            await dbContext.WorkScheduleTemplates.AddAsync(template, cancellationToken).ConfigureAwait(false);
            changed = true;
        }

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            LogSeededDefaults();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied pending migrations for TimeAttendanceDbContext.")]
    private partial void LogMigrationsApplied();

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded default shift definition and schedule template in TimeAttendanceDbContext.")]
    private partial void LogSeededDefaults();
}
