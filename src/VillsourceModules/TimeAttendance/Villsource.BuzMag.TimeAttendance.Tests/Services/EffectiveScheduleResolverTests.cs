using System.Net;
using FSH.Framework.Core.Exceptions;
using Mediator;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;
using Villsource.BuzMag.MasterData.Contracts.v1.Holidays;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Assignments;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleTemplates;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Shifts;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Domain.Assignments;
using Villsource.BuzMag.TimeAttendance.Domain.Roster;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;
using Villsource.BuzMag.TimeAttendance.Domain.Shifts;
using Villsource.BuzMag.TimeAttendance.Features.v1.Assignments;
using Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleResolution;
using Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleTemplates;
using Villsource.BuzMag.TimeAttendance.Features.v1.Shifts;
using Villsource.BuzMag.TimeAttendance.Services;
using Villsource.BuzMag.TimeAttendance.Tests.Helpers;
using Xunit;

namespace Villsource.BuzMag.TimeAttendance.Tests.Services;

public sealed class EffectiveScheduleResolverTests
{
    private readonly TimeAttendanceTestContextFactory _contextFactory = new();

    private static ShiftDefinition CreateDayShift(
        string code = "DAY",
        TimeOnly? firstHalfEndTime = null,
        TimeOnly? secondHalfStartTime = null) =>
        ShiftDefinition.Create(
            code: code,
            name: $"Shift {code}",
            startTime: new TimeOnly(9, 0),
            endTime: new TimeOnly(18, 0),
            breakMinutes: 60,
            expectedWorkMinutes: 480,
            crossesMidnight: false,
            firstHalfEndTime: firstHalfEndTime ?? new TimeOnly(13, 0),
            secondHalfStartTime: secondHalfStartTime ?? new TimeOnly(14, 0));

    private static WorkScheduleTemplate CreateMonToFriTemplate(
        string code,
        HolidayBehavior holidayBehavior,
        Guid shiftId)
    {
        var template = WorkScheduleTemplate.Create(code, $"Template {code}", ScheduleMode.FixedWeekly, holidayBehavior);
        template.SetPatternDays(
        [
            (0, true, null),
            (1, false, shiftId),
            (2, false, shiftId),
            (3, false, shiftId),
            (4, false, shiftId),
            (5, false, shiftId),
            (6, true, null)
        ]);
        return template;
    }

    private static HolidayEntryDto CreateHoliday(string calendarRefId, DateOnly date, string name) =>
        new(
            RefId: $"he-{Guid.NewGuid():N}"[..16],
            HolidayCalendarRefId: calendarRefId,
            HolidayDate: date,
            Year: date.Year,
            Name: name,
            InternationalName: name,
            HolidayType: "PUBLIC_HOLIDAY",
            SubstituteForDate: null,
            IsPaidByDefault: true);

    private static WorkerScheduleContextDto CreateWorkerContext(
        string employeeRefId,
        string legalEntityRefId = "LE-01",
        string? branchRefId = "BR-01") =>
        new(
            WorkRelationshipRefId: employeeRefId,
            PersonRefId: "PER-01",
            UserId: null,
            WorkerCode: "EMP001",
            FullName: "Test Worker",
            InternationalFullName: "Test Worker",
            LegalEntityRefId: legalEntityRefId,
            WorkLocationTaxBranchRefId: branchRefId,
            OrgUnitRefId: "OU-01",
            PositionRefId: "POS-01",
            HireDate: new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            IsActive: true);

    private static void SetupOrgCalendar(
        IPeopleDirectoryService peopleDirectory,
        ISender sender,
        string employeeRefId,
        string? effectiveCalendarRefId,
        string? branchCalendarRefId = null,
        string? legalEntityCalendarRefId = null,
        string legalEntityRefId = "LE-01",
        string? branchRefId = "BR-01")
    {
        peopleDirectory.GetWorkerScheduleContextByRefIdAsync(employeeRefId, Arg.Any<DateTimeOffset?>(), Arg.Any<CancellationToken>())
            .Returns(CreateWorkerContext(employeeRefId, legalEntityRefId, branchRefId));

        sender.Send(
                Arg.Is<ResolveOrganizationHolidayCalendarQuery>(q =>
                    q.LegalEntityRefId == legalEntityRefId && q.TaxBranchRefId == branchRefId),
                Arg.Any<CancellationToken>())
            .Returns(new OrganizationHolidayCalendarDto(
                EffectiveHolidayCalendarRefId: effectiveCalendarRefId,
                BranchHolidayCalendarRefId: branchCalendarRefId,
                LegalEntityHolidayCalendarRefId: legalEntityCalendarRefId,
                TaxBranchRefId: branchRefId,
                LegalEntityRefId: legalEntityRefId));
    }

    private static void SetupHolidays(
        ISender sender,
        string calendarRefId,
        params HolidayEntryDto[] holidays)
    {
        sender.Send(
                Arg.Is<GetHolidaysInRangeQuery>(q => q.HolidayCalendarRefId == calendarRefId),
                Arg.Any<CancellationToken>())
            .Returns(holidays);
    }

    [Fact]
    public async Task FixedWeekly_AutoOff_Should_Resolve_Midweek_Holiday_And_Sunday_Holiday_Correctly()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-001";
        const string calendarRefId = "HC-001";

        ShiftDefinition dayShift = CreateDayShift();
        WorkScheduleTemplate template = CreateMonToFriTemplate("OFFICE_STD", HolidayBehavior.AutoOff, dayShift.Id);
        var assignment = EmployeeScheduleAssignment.Create(
            employeeRefId,
            template.Id,
            new DateOnly(2026, 1, 1));

        db.ShiftDefinitions.Add(dayShift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, calendarRefId);

        var wednesday = new DateOnly(2026, 1, 7);
        var sunday = new DateOnly(2026, 1, 11);
        SetupHolidays(
            sender,
            calendarRefId,
            CreateHoliday(calendarRefId, wednesday, "Midweek Holiday"),
            CreateHoliday(calendarRefId, sunday, "Sunday Holiday"));

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        IReadOnlyList<EffectiveDayScheduleDto> schedule = await resolver.ResolveScheduleAsync(
            employeeRefId,
            new DateOnly(2026, 1, 5),
            sunday);

        schedule.Count.ShouldBe(7);

        EffectiveDayScheduleDto mondayResult = schedule[0];
        mondayResult.DayType.ShouldBe(EffectiveDayType.WorkingDay.Key);
        mondayResult.ShiftDefinitionRefId.ShouldBe(dayShift.ReferenceId);
        mondayResult.StartTime.ShouldBe(new TimeOnly(9, 0));
        mondayResult.EndTime.ShouldBe(new TimeOnly(18, 0));
        mondayResult.ExpectedWorkMinutes.ShouldBe(480);
        mondayResult.IsPublicHoliday.ShouldBeFalse();
        mondayResult.HolidayName.ShouldBeNull();
        mondayResult.ResolutionSource.ShouldBe(ScheduleResolutionSource.SchedulePattern.Key);

        EffectiveDayScheduleDto wednesdayResult = schedule[2];
        wednesdayResult.Date.ShouldBe(wednesday);
        wednesdayResult.DayType.ShouldBe(EffectiveDayType.PublicHolidayOff.Key);
        wednesdayResult.ShiftDefinitionRefId.ShouldBeNull();
        wednesdayResult.ExpectedWorkMinutes.ShouldBe(0);
        wednesdayResult.IsPublicHoliday.ShouldBeTrue();
        wednesdayResult.HolidayName.ShouldBe("Midweek Holiday");
        wednesdayResult.ResolutionSource.ShouldBe(ScheduleResolutionSource.HolidayRule.Key);

        EffectiveDayScheduleDto saturdayResult = schedule[5];
        saturdayResult.DayType.ShouldBe(EffectiveDayType.WeeklyOff.Key);
        saturdayResult.ExpectedWorkMinutes.ShouldBe(0);
        saturdayResult.IsPublicHoliday.ShouldBeFalse();

        EffectiveDayScheduleDto sundayResult = schedule[6];
        sundayResult.Date.ShouldBe(sunday);
        sundayResult.DayType.ShouldBe(EffectiveDayType.WeeklyOff.Key);
        sundayResult.ShiftDefinitionRefId.ShouldBeNull();
        sundayResult.ExpectedWorkMinutes.ShouldBe(0);
        sundayResult.IsPublicHoliday.ShouldBeTrue();
        sundayResult.HolidayName.ShouldBe("Sunday Holiday");
        sundayResult.ResolutionSource.ShouldBe(ScheduleResolutionSource.SchedulePattern.Key);
    }

    [Fact]
    public async Task WorkAsScheduled_With_Published_And_Draft_Roster_Should_Apply_Exact_Precedence()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-RETAIL";
        const string calendarRefId = "HC-RETAIL";

        ShiftDefinition regularShift = CreateDayShift("REG");
        ShiftDefinition swapShift = ShiftDefinition.Create(
            "SWAP",
            "Swap Afternoon",
            new TimeOnly(13, 0),
            new TimeOnly(21, 0),
            breakMinutes: 30,
            expectedWorkMinutes: 450,
            crossesMidnight: false);

        var template = WorkScheduleTemplate.Create("RETAIL_7D", "Retail 7-Day", ScheduleMode.FixedWeekly, HolidayBehavior.WorkAsScheduled);
        template.SetPatternDays(Enumerable.Range(0, 7).Select(d => (d, false, (Guid?)regularShift.Id)).ToArray());

        var assignment = EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 2, 1));

        var dayHolidayWork = new DateOnly(2026, 2, 2);
        var dayRosterSwap = new DateOnly(2026, 2, 3);
        var dayRosterWeeklyOff = new DateOnly(2026, 2, 4);
        var dayRosterHolidayOff = new DateOnly(2026, 2, 5);
        var dayDraftIgnored = new DateOnly(2026, 2, 6);
        var dayHolidayRosterSwap = new DateOnly(2026, 2, 7);

        db.ShiftDefinitions.AddRange(regularShift, swapShift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        db.ShiftRosterEntries.AddRange(
            ShiftRosterEntry.Create(employeeRefId, dayRosterSwap, RosterEntryType.WorkingShift, swapShift.Id, status: RosterStatus.Published),
            ShiftRosterEntry.Create(employeeRefId, dayRosterWeeklyOff, RosterEntryType.WeeklyOff, status: RosterStatus.Published),
            ShiftRosterEntry.Create(employeeRefId, dayRosterHolidayOff, RosterEntryType.HolidayOff, status: RosterStatus.Published),
            ShiftRosterEntry.Create(employeeRefId, dayDraftIgnored, RosterEntryType.WeeklyOff, status: RosterStatus.Draft),
            ShiftRosterEntry.Create(employeeRefId, dayHolidayRosterSwap, RosterEntryType.WorkingShift, swapShift.Id, status: RosterStatus.Published));
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, calendarRefId);
        SetupHolidays(
            sender,
            calendarRefId,
            CreateHoliday(calendarRefId, dayHolidayWork, "Retail Holiday 1"),
            CreateHoliday(calendarRefId, dayHolidayRosterSwap, "Retail Holiday 2"));

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        IReadOnlyList<EffectiveDayScheduleDto> schedule = await resolver.ResolveScheduleAsync(
            employeeRefId,
            dayHolidayWork,
            dayHolidayRosterSwap);

        schedule.Count.ShouldBe(6);

        EffectiveDayScheduleDto r0 = schedule[0];
        r0.DayType.ShouldBe(EffectiveDayType.HolidayWorkingDay.Key);
        r0.ShiftDefinitionRefId.ShouldBe(regularShift.ReferenceId);
        r0.ExpectedWorkMinutes.ShouldBe(480);
        r0.IsPublicHoliday.ShouldBeTrue();
        r0.ResolutionSource.ShouldBe(ScheduleResolutionSource.HolidayRule.Key);

        EffectiveDayScheduleDto r1 = schedule[1];
        r1.DayType.ShouldBe(EffectiveDayType.WorkingDay.Key);
        r1.ShiftDefinitionRefId.ShouldBe(swapShift.ReferenceId);
        r1.ResolutionSource.ShouldBe(ScheduleResolutionSource.Roster.Key);

        EffectiveDayScheduleDto r2 = schedule[2];
        r2.DayType.ShouldBe(EffectiveDayType.WeeklyOff.Key);
        r2.ShiftDefinitionRefId.ShouldBeNull();
        r2.ResolutionSource.ShouldBe(ScheduleResolutionSource.Roster.Key);

        EffectiveDayScheduleDto r3 = schedule[3];
        r3.DayType.ShouldBe(EffectiveDayType.PublicHolidayOff.Key);
        r3.IsPublicHoliday.ShouldBeTrue();
        r3.ResolutionSource.ShouldBe(ScheduleResolutionSource.Roster.Key);

        EffectiveDayScheduleDto r4 = schedule[4];
        r4.DayType.ShouldBe(EffectiveDayType.WorkingDay.Key);
        r4.ShiftDefinitionRefId.ShouldBe(regularShift.ReferenceId);
        r4.ResolutionSource.ShouldBe(ScheduleResolutionSource.SchedulePattern.Key);

        EffectiveDayScheduleDto r5 = schedule[5];
        r5.DayType.ShouldBe(EffectiveDayType.HolidayWorkingDay.Key);
        r5.ShiftDefinitionRefId.ShouldBe(swapShift.ReferenceId);
        r5.IsPublicHoliday.ShouldBeTrue();
        r5.ResolutionSource.ShouldBe(ScheduleResolutionSource.Roster.Key);
    }

    [Fact]
    public async Task HalfDay_HolidayBehavior_Should_Return_Half_WorkMinutes_And_FirstHalfEndTime()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-HALF";
        const string calendarRefId = "HC-HALF";

        ShiftDefinition shiftWithHalf = CreateDayShift(
            "HALF_DEF",
            firstHalfEndTime: new TimeOnly(12, 30),
            secondHalfStartTime: new TimeOnly(13, 30));

        WorkScheduleTemplate template = CreateMonToFriTemplate("HALF_TPL", HolidayBehavior.HalfDay, shiftWithHalf.Id);
        var assignment = EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 3, 1));

        db.ShiftDefinitions.Add(shiftWithHalf);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, calendarRefId);

        var wednesdayHoliday = new DateOnly(2026, 3, 4);
        SetupHolidays(sender, calendarRefId, CreateHoliday(calendarRefId, wednesdayHoliday, "Half Day Holiday"));

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        EffectiveDayScheduleDto day = (await resolver.ResolveScheduleAsync(employeeRefId, wednesdayHoliday, wednesdayHoliday)).Single();

        day.DayType.ShouldBe(EffectiveDayType.HolidayWorkingDay.Key);
        day.ShiftDefinitionRefId.ShouldBe(shiftWithHalf.ReferenceId);
        day.EndTime.ShouldBe(new TimeOnly(12, 30));
        day.ExpectedWorkMinutes.ShouldBe(240);
        day.IsPublicHoliday.ShouldBeTrue();
    }

    [Fact]
    public async Task RotatingCycle_4On2Off_Should_Resolve_Dates_Both_Before_And_After_Anchor()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-ROT";

        ShiftDefinition plantShift = CreateDayShift("PLANT");
        var template = WorkScheduleTemplate.Create("ROT_4_2", "4-On 2-Off", ScheduleMode.RotatingCycle, HolidayBehavior.WorkAsScheduled, cycleLengthDays: 6);
        template.SetPatternDays(
        [
            (1, false, plantShift.Id),
            (2, false, plantShift.Id),
            (3, false, plantShift.Id),
            (4, false, plantShift.Id),
            (5, true, null),
            (6, true, null)
        ]);

        var anchor = new DateOnly(2026, 4, 10);
        var assignment = EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 4, 1), cycleAnchorDate: anchor);

        db.ShiftDefinitions.Add(plantShift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, effectiveCalendarRefId: null);

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        IReadOnlyList<EffectiveDayScheduleDto> schedule = await resolver.ResolveScheduleAsync(employeeRefId, anchor.AddDays(-6), anchor.AddDays(7));

        bool[] expectedWorking = [true, true, true, true, false, false, true, true, true, true, false, false, true, true];
        schedule.Count.ShouldBe(expectedWorking.Length);
        for (int i = 0; i < expectedWorking.Length; i++)
        {
            schedule[i].DayType.ShouldBe(expectedWorking[i] ? EffectiveDayType.WorkingDay.Key : EffectiveDayType.WeeklyOff.Key);
        }
    }

    [Fact]
    public async Task RosterOnly_Should_Return_Unscheduled_Or_AutoOff_Holiday_Or_Published_Roster()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-ROSTER";
        const string calendarRefId = "HC-ROSTER";

        ShiftDefinition shift = CreateDayShift("FLEX");
        var template = WorkScheduleTemplate.Create("ROSTER_ONLY", "Roster Only", ScheduleMode.RosterOnly, HolidayBehavior.AutoOff);
        var assignment = EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 5, 1));
        var d1Unscheduled = new DateOnly(2026, 5, 4);
        var d2Holiday = new DateOnly(2026, 5, 5);
        var d3Rostered = new DateOnly(2026, 5, 6);

        db.ShiftDefinitions.Add(shift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        db.ShiftRosterEntries.Add(ShiftRosterEntry.Create(employeeRefId, d3Rostered, RosterEntryType.WorkingShift, shift.Id, status: RosterStatus.Published));
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, calendarRefId);
        SetupHolidays(sender, calendarRefId, CreateHoliday(calendarRefId, d2Holiday, "Coronation Day"));

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        IReadOnlyList<EffectiveDayScheduleDto> schedule = await resolver.ResolveScheduleAsync(employeeRefId, d1Unscheduled, d3Rostered);

        schedule[0].DayType.ShouldBe(EffectiveDayType.Unscheduled.Key);
        schedule[1].DayType.ShouldBe(EffectiveDayType.PublicHolidayOff.Key);
        schedule[2].DayType.ShouldBe(EffectiveDayType.WorkingDay.Key);
        schedule[2].ShiftDefinitionRefId.ShouldBe(shift.ReferenceId);
    }

    [Fact]
    public async Task OvernightShift_Should_Anchor_To_Start_WorkDate_Without_NextDay_Spill()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-NIGHT";

        var nightShift = ShiftDefinition.Create("NIGHT", "Night Shift", new TimeOnly(22, 0), new TimeOnly(6, 0), 0, 480, true);
        var template = WorkScheduleTemplate.Create("NIGHT_TPL", "Night Template", ScheduleMode.FixedWeekly, HolidayBehavior.AutoOff);
        template.SetPatternDays([(0, true, null), (1, false, nightShift.Id), (2, true, null), (3, true, null), (4, true, null), (5, true, null), (6, true, null)]);
        var assignment = EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 6, 1));

        db.ShiftDefinitions.Add(nightShift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, effectiveCalendarRefId: null);

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        IReadOnlyList<EffectiveDayScheduleDto> schedule = await resolver.ResolveScheduleAsync(employeeRefId, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 2));

        schedule[0].DayType.ShouldBe(EffectiveDayType.WorkingDay.Key);
        schedule[0].CrossesMidnight.ShouldBeTrue();
        schedule[1].DayType.ShouldBe(EffectiveDayType.WeeklyOff.Key);
        schedule[1].CrossesMidnight.ShouldBeFalse();
    }

    [Fact]
    public async Task AssignEmployeeScheduleCommandHandler_Should_Reject_Overlapping_Assignment_With_Conflict()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-OVERLAP";

        ShiftDefinition shift = CreateDayShift();
        WorkScheduleTemplate template = CreateMonToFriTemplate("OVERLAP_TPL", HolidayBehavior.AutoOff, shift.Id);
        var existing = EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30));

        db.ShiftDefinitions.Add(shift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(existing);
        await db.SaveChangesAsync();

        var handler = new AssignEmployeeScheduleCommandHandler(db);
        var overlappingCommand = new AssignEmployeeScheduleCommand(
            EmployeeRefId: employeeRefId,
            WorkScheduleTemplateRefId: template.ReferenceId,
            EffectiveFrom: new DateOnly(2026, 6, 15),
            EffectiveTo: new DateOnly(2026, 12, 31));

        CustomException ex = await Should.ThrowAsync<CustomException>(() =>
            handler.Handle(overlappingCommand, CancellationToken.None).AsTask());

        ex.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ResolveHolidayCalendarRefIdAsync_Should_Follow_AssignmentOverride_Branch_LegalEntity_Fallback()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string empWithOverride = "WR-OVR";
        const string empWithBranch = "WR-BR";
        const string empWithLegalEntity = "WR-LE";

        const string overrideCalRef = "HC-OVR";
        const string branchCalRef = "HC-BR";
        const string legalEntityCalRef = "HC-LE";

        ShiftDefinition shift = CreateDayShift();
        WorkScheduleTemplate template = CreateMonToFriTemplate("CAL_TPL", HolidayBehavior.AutoOff, shift.Id);
        var assignmentWithOverride = EmployeeScheduleAssignment.Create(
            empWithOverride,
            template.Id,
            effectiveFrom: new DateOnly(2026, 1, 1),
            holidayCalendarOverrideRefId: overrideCalRef);

        db.ShiftDefinitions.Add(shift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignmentWithOverride);
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, empWithOverride, branchCalRef, branchCalRef, legalEntityCalRef, "LE-1", "BR-1");
        SetupOrgCalendar(peopleDirectory, sender, empWithBranch, branchCalRef, branchCalRef, legalEntityCalRef, "LE-2", "BR-2");
        SetupOrgCalendar(peopleDirectory, sender, empWithLegalEntity, legalEntityCalRef, null, legalEntityCalRef, "LE-3", "BR-3");

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        var asOf = new DateOnly(2026, 3, 15);

        (await resolver.ResolveHolidayCalendarRefIdAsync(string.Empty, asOf)).ShouldBeNull();
        (await resolver.ResolveHolidayCalendarRefIdAsync(empWithOverride, asOf)).ShouldBe(overrideCalRef);
        (await resolver.ResolveHolidayCalendarRefIdAsync(empWithBranch, asOf)).ShouldBe(branchCalRef);
        (await resolver.ResolveHolidayCalendarRefIdAsync(empWithLegalEntity, asOf)).ShouldBe(legalEntityCalRef);

        await peopleDirectory.DidNotReceive().GetWorkerScheduleContextByRefIdAsync(
            empWithOverride,
            Arg.Any<DateTimeOffset?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveScheduleAsync_Should_Batch_Holiday_Queries_Once_Per_Distinct_Calendar()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-BATCH";
        const string calA = "HC-A";
        const string calB = "HC-B";

        ShiftDefinition shift = CreateDayShift();
        WorkScheduleTemplate template = CreateMonToFriTemplate("BATCH_TPL", HolidayBehavior.AutoOff, shift.Id);

        db.ShiftDefinitions.Add(shift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.AddRange(
            EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 14), holidayCalendarOverrideRefId: calA),
            EmployeeScheduleAssignment.Create(employeeRefId, template.Id, new DateOnly(2026, 7, 15), new DateOnly(2026, 7, 28)));
        await db.SaveChangesAsync();

        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, calB);
        SetupHolidays(sender, calA, CreateHoliday(calA, new DateOnly(2026, 7, 8), "CalA Holiday"));
        SetupHolidays(sender, calB, CreateHoliday(calB, new DateOnly(2026, 7, 22), "CalB Holiday"));

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        var fromDate = new DateOnly(2026, 7, 1);
        var toDate = new DateOnly(2026, 7, 28);
        IReadOnlyList<EffectiveDayScheduleDto> schedule = await resolver.ResolveScheduleAsync(employeeRefId, fromDate, toDate);

        schedule.Count.ShouldBe(28);
        schedule.Single(d => d.Date == new DateOnly(2026, 7, 8)).DayType.ShouldBe(EffectiveDayType.PublicHolidayOff.Key);
        schedule.Single(d => d.Date == new DateOnly(2026, 7, 22)).DayType.ShouldBe(EffectiveDayType.PublicHolidayOff.Key);

        await sender.Received(1).Send(
            Arg.Is<GetHolidaysInRangeQuery>(q => q.HolidayCalendarRefId == calA && q.FromDate == fromDate && q.ToDate == toDate),
            Arg.Any<CancellationToken>());
        await sender.Received(1).Send(
            Arg.Is<GetHolidaysInRangeQuery>(q => q.HolidayCalendarRefId == calB && q.FromDate == fromDate && q.ToDate == toDate),
            Arg.Any<CancellationToken>());
        await peopleDirectory.Received(1).GetWorkerScheduleContextByRefIdAsync(
            employeeRefId,
            Arg.Any<DateTimeOffset?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveScheduleAsync_And_Validator_Should_Reject_Invalid_Date_Ranges()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        var resolver = new EffectiveScheduleResolver(db, Substitute.For<IPeopleDirectoryService>(), Substitute.For<ISender>());
        const string employeeRefId = "WR-VAL";

        (await Should.ThrowAsync<CustomException>(() =>
            resolver.ResolveScheduleAsync(employeeRefId, new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 9))))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        (await Should.ThrowAsync<CustomException>(() =>
            resolver.ResolveScheduleAsync(employeeRefId, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 1).AddDays(731))))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var validator = new ResolveEmployeeScheduleQueryValidator();
        (await validator.ValidateAsync(new ResolveEmployeeScheduleQuery(employeeRefId, new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 9)), CancellationToken.None))
            .IsValid.ShouldBeFalse();
        (await validator.ValidateAsync(new ResolveEmployeeScheduleQuery(employeeRefId, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 1).AddDays(730)), CancellationToken.None))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task QueryHandlers_Should_Delegate_To_Resolver()
    {
        var resolver = Substitute.For<IEffectiveScheduleResolver>();
        const string employeeRefId = "WR-Q";
        const string calendarRefId = "HC-Q";
        var from = new DateOnly(2026, 1, 1);
        var to = new DateOnly(2026, 1, 3);
        IReadOnlyList<EffectiveDayScheduleDto> expectedSchedule =
        [
            new(from, EffectiveDayType.WorkingDay.Key, null, null, null, null, null, false, 480, false, null, ScheduleResolutionSource.SchedulePattern.Key)
        ];

        resolver.ResolveScheduleAsync(employeeRefId, from, to, Arg.Any<CancellationToken>()).Returns(expectedSchedule);
        resolver.ResolveHolidayCalendarRefIdAsync(employeeRefId, from, Arg.Any<CancellationToken>()).Returns(calendarRefId);

        (await new ResolveEmployeeScheduleQueryHandler(resolver).Handle(new ResolveEmployeeScheduleQuery(employeeRefId, from, to), CancellationToken.None))
            .ShouldBe(expectedSchedule);
        (await new GetEmployeeHolidayCalendarRefIdQueryHandler(resolver).Handle(new GetEmployeeHolidayCalendarRefIdQuery(employeeRefId, from), CancellationToken.None))
            .ShouldBe(calendarRefId);
    }

    [Fact]
    public async Task SetPatternDays_Should_Update_Existing_DayIndex_InPlace_And_SoftDelete_Removed_Days()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        ShiftDefinition shiftA = CreateDayShift("SHIFT_A");
        ShiftDefinition shiftB = CreateDayShift("SHIFT_B");
        WorkScheduleTemplate template = CreateMonToFriTemplate("INPLACE_TPL", HolidayBehavior.AutoOff, shiftA.Id);

        db.ShiftDefinitions.AddRange(shiftA, shiftB);
        db.WorkScheduleTemplates.Add(template);
        await db.SaveChangesAsync();

        Guid originalMondayId = template.PatternDays.Single(d => d.DayIndex == 1 && !d.IsDeleted).Id;

        template.SetPatternDays([(0, true, null), (1, false, shiftB.Id), (2, false, shiftA.Id)]);
        await db.SaveChangesAsync();

        var activeDays = template.PatternDays.Where(d => !d.IsDeleted).ToList();
        activeDays.Count.ShouldBe(3);
        activeDays.Single(d => d.DayIndex == 1).Id.ShouldBe(originalMondayId);
        activeDays.Single(d => d.DayIndex == 1).ShiftDefinitionId.ShouldBe(shiftB.Id);
        template.PatternDays.Where(d => d.IsDeleted).Select(d => d.DayIndex).OrderBy(x => x).ShouldBe([3, 4, 5, 6]);
    }

    [Fact]
    public async Task UpdateWorkScheduleTemplate_To_RosterOnly_Should_SoftDelete_PatternDays()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        ShiftDefinition shift = CreateDayShift("ROSTER_TPL_SHIFT");
        WorkScheduleTemplate template = CreateMonToFriTemplate("TO_ROSTER_TPL", HolidayBehavior.AutoOff, shift.Id);

        db.ShiftDefinitions.Add(shift);
        db.WorkScheduleTemplates.Add(template);
        await db.SaveChangesAsync();

        await new UpdateWorkScheduleTemplateCommandHandler(db).Handle(
            new UpdateWorkScheduleTemplateCommand(template.ReferenceId, "Now Roster Only", ScheduleMode.RosterOnly.Key, HolidayBehavior.AutoOff.Key, null),
            CancellationToken.None);

        template.PatternDays.Where(d => !d.IsDeleted).ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteShiftDefinition_And_DeleteWorkScheduleTemplate_Should_Reject_When_InUse()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        ShiftDefinition shift = CreateDayShift("INUSE_SHIFT");
        WorkScheduleTemplate template = CreateMonToFriTemplate("INUSE_TPL", HolidayBehavior.AutoOff, shift.Id);
        var assignment = EmployeeScheduleAssignment.Create("WR-INUSE", template.Id, new DateOnly(2026, 1, 1));

        db.ShiftDefinitions.Add(shift);
        db.WorkScheduleTemplates.Add(template);
        db.EmployeeScheduleAssignments.Add(assignment);
        await db.SaveChangesAsync();

        (await Should.ThrowAsync<CustomException>(() =>
            new DeleteShiftDefinitionCommandHandler(db).Handle(new DeleteShiftDefinitionCommand(shift.ReferenceId), CancellationToken.None).AsTask()))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);

        (await Should.ThrowAsync<CustomException>(() =>
            new DeleteWorkScheduleTemplateCommandHandler(db).Handle(new DeleteWorkScheduleTemplateCommand(template.ReferenceId), CancellationToken.None).AsTask()))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public void ShiftDefinition_Should_Validate_SameDay_And_Overnight_TimeOrder()
    {
        Should.Throw<ArgumentException>(() =>
            ShiftDefinition.Create("BAD_DAY", "Bad Day Shift", new TimeOnly(18, 0), new TimeOnly(9, 0), 0, 480, false));
        Should.Throw<ArgumentException>(() =>
            ShiftDefinition.Create("BAD_NIGHT", "Bad Night Shift", new TimeOnly(9, 0), new TimeOnly(18, 0), 0, 480, true));
    }

    [Fact]
    public async Task ResolveHolidayCalendarRefIdAsync_Should_Query_PeopleDirectory_At_EndOfDayUtc()
    {
        await using TimeAttendanceDbContext db = _contextFactory.CreateContext();
        const string employeeRefId = "WR-UTC";
        const string branchCalRef = "HC-UTC";
        var peopleDirectory = Substitute.For<IPeopleDirectoryService>();
        var sender = Substitute.For<ISender>();
        SetupOrgCalendar(peopleDirectory, sender, employeeRefId, branchCalRef);

        var resolver = new EffectiveScheduleResolver(db, peopleDirectory, sender);
        var asOf = new DateOnly(2026, 3, 15);
        await resolver.ResolveHolidayCalendarRefIdAsync(employeeRefId, asOf);

        var expectedUtc = new DateTimeOffset(asOf.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));
        await peopleDirectory.Received(1).GetWorkerScheduleContextByRefIdAsync(employeeRefId, expectedUtc, Arg.Any<CancellationToken>());
    }
}
