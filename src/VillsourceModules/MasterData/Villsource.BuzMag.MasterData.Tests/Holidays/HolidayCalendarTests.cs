using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.Holidays;
using Villsource.BuzMag.MasterData.Domain.Holidays;
using Villsource.BuzMag.MasterData.Features.v1.Holidays.Commands;
using Villsource.BuzMag.MasterData.Features.v1.Holidays.Queries;
using Villsource.BuzMag.MasterData.Tests.Support;
using Xunit;

namespace Villsource.BuzMag.MasterData.Tests.Holidays;

public sealed class HolidayCalendarTests
{
    [Fact]
    public async Task HolidayCalendar_Crud_Lifecycle_Should_Work()
    {
        using var db = MasterDataTestDbFactory.Create();
        var createHandler = new CreateHolidayCalendarCommandHandler(db);
        var updateHandler = new UpdateHolidayCalendarCommandHandler(db);
        var deactivateHandler = new DeactivateHolidayCalendarCommandHandler(db);
        var activateHandler = new ActivateHolidayCalendarCommandHandler(db);
        var deleteHandler = new DeleteHolidayCalendarCommandHandler(db);
        var getByRefIdHandler = new GetHolidayCalendarByRefIdQueryHandler(db);
        var getByCodeHandler = new GetHolidayCalendarByCodeQueryHandler(db);
        var searchHandler = new SearchHolidayCalendarsQueryHandler(db);

        string refId = await createHandler.Handle(
            new CreateHolidayCalendarCommand(" th-public ", "วันหยุดราชการไทย", "Thailand Public Holidays", "th", "Official TH calendar"),
            CancellationToken.None);

        refId.ShouldNotBeNullOrWhiteSpace();

        // Duplicate code conflict
        await Should.ThrowAsync<CustomException>(() =>
            createHandler.Handle(
                new CreateHolidayCalendarCommand("TH-PUBLIC", "Duplicate", "Duplicate", "TH"),
                CancellationToken.None).AsTask());

        var byCode = await getByCodeHandler.Handle(new GetHolidayCalendarByCodeQuery("th-public"), CancellationToken.None);
        byCode.RefId.ShouldBe(refId);
        byCode.Code.ShouldBe("TH-PUBLIC");
        byCode.CountryCode.ShouldBe("TH");
        byCode.IsActive.ShouldBeTrue();

        await updateHandler.Handle(
            new UpdateHolidayCalendarCommand(refId, "วันหยุดบริษัท", "Company Holidays", "TH", "Updated description"),
            CancellationToken.None);

        var updated = await getByRefIdHandler.Handle(new GetHolidayCalendarByRefIdQuery(refId), CancellationToken.None);
        updated.Name.ShouldBe("วันหยุดบริษัท");
        updated.InternationalName.ShouldBe("Company Holidays");
        updated.Description.ShouldBe("Updated description");

        await deactivateHandler.Handle(new DeactivateHolidayCalendarCommand(refId), CancellationToken.None);
        (await getByRefIdHandler.Handle(new GetHolidayCalendarByRefIdQuery(refId), CancellationToken.None)).IsActive.ShouldBeFalse();

        await activateHandler.Handle(new ActivateHolidayCalendarCommand(refId), CancellationToken.None);
        (await getByRefIdHandler.Handle(new GetHolidayCalendarByRefIdQuery(refId), CancellationToken.None)).IsActive.ShouldBeTrue();

        var page = await searchHandler.Handle(new SearchHolidayCalendarsQuery(CountryCode: "TH", Keyword: "Company"), CancellationToken.None);
        page.TotalCount.ShouldBe(1);
        page.Items.Single().RefId.ShouldBe(refId);

        await deleteHandler.Handle(new DeleteHolidayCalendarCommand(refId), CancellationToken.None);
        await Should.ThrowAsync<NotFoundException>(() =>
            getByRefIdHandler.Handle(new GetHolidayCalendarByRefIdQuery(refId), CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task HolidayCalendar_Delete_Should_Throw_For_SystemTemplate()
    {
        using var db = MasterDataTestDbFactory.Create();
        var createHandler = new CreateHolidayCalendarCommandHandler(db);
        var deleteHandler = new DeleteHolidayCalendarCommandHandler(db);

        string refId = await createHandler.Handle(
            new CreateHolidayCalendarCommand("TH-SYS", "วันหยุดระบบ", "System Holidays", "TH", IsSystemTemplate: true),
            CancellationToken.None);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            deleteHandler.Handle(new DeleteHolidayCalendarCommand(refId), CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task HolidayEntry_Upsert_Update_And_Remove_Should_Work()
    {
        using var db = MasterDataTestDbFactory.Create();
        var calendar = HolidayCalendar.Create("TH-2026", "TH 2026", "TH 2026", "TH");
        db.HolidayCalendars.Add(calendar);
        await db.SaveChangesAsync();

        var upsertHandler = new UpsertHolidayEntryCommandHandler(db);
        var listHandler = new GetHolidayEntriesByYearQueryHandler(db);
        var removeHandler = new RemoveHolidayEntryCommandHandler(db);

        string entryRefId = await upsertHandler.Handle(
            new UpsertHolidayEntryCommand(
                calendar.ReferenceId,
                new DateOnly(2026, 4, 13),
                "สงกรานต์",
                "Songkran Day",
                HolidayType.National.Key),
            CancellationToken.None);

        // Upsert same date updates existing entry without creating a duplicate
        string updatedEntryRefId = await upsertHandler.Handle(
            new UpsertHolidayEntryCommand(
                calendar.ReferenceId,
                new DateOnly(2026, 4, 13),
                "วันสงกรานต์",
                "Songkran Festival",
                HolidayType.Special.Key,
                SubstituteForDate: new DateOnly(2026, 4, 12),
                IsPaidByDefault: false),
            CancellationToken.None);

        updatedEntryRefId.ShouldBe(entryRefId);

        var entries = await listHandler.Handle(new GetHolidayEntriesByYearQuery(calendar.ReferenceId, 2026), CancellationToken.None);
        entries.Count.ShouldBe(1);
        entries[0].RefId.ShouldBe(entryRefId);
        entries[0].HolidayCalendarRefId.ShouldBe(calendar.ReferenceId);
        entries[0].Name.ShouldBe("วันสงกรานต์");
        entries[0].InternationalName.ShouldBe("Songkran Festival");
        entries[0].HolidayType.ShouldBe(HolidayType.Special.Key);
        entries[0].SubstituteForDate.ShouldBe(new DateOnly(2026, 4, 12));
        entries[0].IsPaidByDefault.ShouldBeFalse();

        await removeHandler.Handle(new RemoveHolidayEntryCommand(calendar.ReferenceId, entryRefId), CancellationToken.None);

        var afterRemove = await listHandler.Handle(new GetHolidayEntriesByYearQuery(calendar.ReferenceId, 2026), CancellationToken.None);
        afterRemove.ShouldBeEmpty();
    }

    [Fact]
    public async Task CloneHolidayCalendarYear_Should_Shift_ClampLeapDay_HandleOverwrite_And_KeepSourceImmutable()
    {
        using var db = MasterDataTestDbFactory.Create();
        var source = HolidayCalendar.Create("SRC", "Source", "Source", "TH");
        var target = HolidayCalendar.Create("TGT", "Target", "Target", "TH");
        db.HolidayCalendars.AddRange(source, target);

        // Source 2024 (leap year)
        var newYear = HolidayEntry.Create(source.Id, new DateOnly(2024, 1, 1), "New Year", "New Year", HolidayType.National);
        var leapDay = HolidayEntry.Create(source.Id, new DateOnly(2024, 2, 29), "Leap Day", "Leap Day", HolidayType.Special);
        var subDay = HolidayEntry.Create(
            source.Id,
            new DateOnly(2024, 5, 6),
            "Coronation Substitute",
            "Coronation Substitute",
            HolidayType.Substitute,
            substituteForDate: new DateOnly(2024, 5, 4));

        // Pre-existing target entry on 2025-01-01
        var existingTargetNewYear = HolidayEntry.Create(target.Id, new DateOnly(2025, 1, 1), "Existing NY", "Existing NY", HolidayType.Company);

        db.HolidayEntries.AddRange(newYear, leapDay, subDay, existingTargetNewYear);
        await db.SaveChangesAsync();

        var cloneHandler = new CloneHolidayCalendarYearCommandHandler(db);

        // First clone with OverwriteExisting = false
        var firstResult = await cloneHandler.Handle(
            new CloneHolidayCalendarYearCommand(source.ReferenceId, 2024, target.ReferenceId, 2025, OverwriteExisting: false),
            CancellationToken.None);

        firstResult.CopiedCount.ShouldBe(2);
        firstResult.SkippedCount.ShouldBe(1);
        firstResult.OverwrittenCount.ShouldBe(0);

        var target2025 = await db.HolidayEntries
            .Where(e => e.HolidayCalendarId == target.Id && e.Year == 2025)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(CancellationToken.None);

        target2025.Count.ShouldBe(3);
        target2025[0].Name.ShouldBe("Existing NY");
        target2025[1].HolidayDate.ShouldBe(new DateOnly(2025, 2, 28));
        target2025[1].Name.ShouldBe("Leap Day");
        target2025[2].HolidayDate.ShouldBe(new DateOnly(2025, 5, 6));
        target2025[2].SubstituteForDate.ShouldBe(new DateOnly(2025, 5, 4));

        // Second clone with OverwriteExisting = true
        var secondResult = await cloneHandler.Handle(
            new CloneHolidayCalendarYearCommand(source.ReferenceId, 2024, target.ReferenceId, 2025, OverwriteExisting: true),
            CancellationToken.None);

        secondResult.CopiedCount.ShouldBe(0);
        secondResult.SkippedCount.ShouldBe(0);
        secondResult.OverwrittenCount.ShouldBe(3);

        var overwrittenNewYear = await db.HolidayEntries
            .SingleAsync(e => e.HolidayCalendarId == target.Id && e.HolidayDate == new DateOnly(2025, 1, 1), CancellationToken.None);
        overwrittenNewYear.Name.ShouldBe("New Year");
        overwrittenNewYear.HolidayType.ShouldBe(HolidayType.National);

        // Verify source entries remain completely untouched
        var source2024 = await db.HolidayEntries
            .Where(e => e.HolidayCalendarId == source.Id && e.Year == 2024)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(CancellationToken.None);
        source2024.Count.ShouldBe(3);
        source2024[1].HolidayDate.ShouldBe(new DateOnly(2024, 2, 29));
        source2024[2].SubstituteForDate.ShouldBe(new DateOnly(2024, 5, 4));
    }

    [Fact]
    public async Task CloneHolidayCalendarYear_Should_Skip_WithinBatch_LeapDay_Collision()
    {
        using var db = MasterDataTestDbFactory.Create();
        var source = HolidayCalendar.Create("SRC-COL", "Source", "Source", "TH");
        var target = HolidayCalendar.Create("TGT-COL", "Target", "Target", "TH");
        db.HolidayCalendars.AddRange(source, target);

        db.HolidayEntries.AddRange(
            HolidayEntry.Create(source.Id, new DateOnly(2024, 2, 28), "Feb 28", "Feb 28", HolidayType.Company),
            HolidayEntry.Create(source.Id, new DateOnly(2024, 2, 29), "Feb 29", "Feb 29", HolidayType.Special));
        await db.SaveChangesAsync();

        var cloneHandler = new CloneHolidayCalendarYearCommandHandler(db);
        var result = await cloneHandler.Handle(
            new CloneHolidayCalendarYearCommand(source.ReferenceId, 2024, target.ReferenceId, 2025, OverwriteExisting: true),
            CancellationToken.None);

        result.CopiedCount.ShouldBe(1);
        result.SkippedCount.ShouldBe(1);
        result.OverwrittenCount.ShouldBe(0);

        var targetEntries = await db.HolidayEntries
            .Where(e => e.HolidayCalendarId == target.Id)
            .ToListAsync(CancellationToken.None);
        targetEntries.Count.ShouldBe(1);
        targetEntries[0].HolidayDate.ShouldBe(new DateOnly(2025, 2, 28));
        targetEntries[0].Name.ShouldBe("Feb 28");
    }

    [Fact]
    public async Task GetHolidaysInRange_Should_Respect_Boundaries_TenantIsolation_And_SoftDelete()
    {
        string dbName = $"holiday-range-{Guid.NewGuid():N}";
        string calendarRefId;

        using (var dbA = MasterDataTestDbFactory.Create(dbName, tenantId: "tenant-a"))
        {
            var cal = HolidayCalendar.Create("TH-RANGE", "Range Test", "Range Test", "TH");
            calendarRefId = cal.ReferenceId;
            dbA.HolidayCalendars.Add(cal);

            var deleted = HolidayEntry.Create(cal.Id, new DateOnly(2026, 4, 14), "Deleted Day", "Deleted Day", HolidayType.Company);
            deleted.Delete("tester");

            dbA.HolidayEntries.AddRange(
                HolidayEntry.Create(cal.Id, new DateOnly(2026, 4, 12), "Before", "Before", HolidayType.National),
                HolidayEntry.Create(cal.Id, new DateOnly(2026, 4, 13), "Start Boundary", "Start Boundary", HolidayType.National),
                deleted,
                HolidayEntry.Create(cal.Id, new DateOnly(2026, 4, 15), "End Boundary", "End Boundary", HolidayType.National),
                HolidayEntry.Create(cal.Id, new DateOnly(2026, 4, 16), "After", "After", HolidayType.National));
            await dbA.SaveChangesAsync();

            var handlerA = new GetHolidaysInRangeQueryHandler(dbA);
            var resultsA = await handlerA.Handle(
                new GetHolidaysInRangeQuery(calendarRefId, new DateOnly(2026, 4, 13), new DateOnly(2026, 4, 15)),
                CancellationToken.None);

            resultsA.Count.ShouldBe(2);
            resultsA.Select(r => r.HolidayDate).ShouldBe([new DateOnly(2026, 4, 13), new DateOnly(2026, 4, 15)]);
        }

        using (var dbB = MasterDataTestDbFactory.Create(dbName, tenantId: "tenant-b"))
        {
            var handlerB = new GetHolidaysInRangeQueryHandler(dbB);
            var resultsB = await handlerB.Handle(
                new GetHolidaysInRangeQuery(calendarRefId, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)),
                CancellationToken.None);

            resultsB.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task GetHolidaysInRange_Should_Return_Empty_When_Calendar_Is_Deactivated_Or_Deleted_And_Return_RefIds()
    {
        using var db = MasterDataTestDbFactory.Create();
        var cal = HolidayCalendar.Create("TH-STATE", "State Test", "State Test", "TH");
        db.HolidayCalendars.Add(cal);
        var entry = HolidayEntry.Create(cal.Id, new DateOnly(2026, 4, 13), "Songkran", "Songkran", HolidayType.National);
        db.HolidayEntries.Add(entry);
        await db.SaveChangesAsync();

        var handler = new GetHolidaysInRangeQueryHandler(db);
        var results = await handler.Handle(
            new GetHolidaysInRangeQuery(cal.ReferenceId, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)),
            CancellationToken.None);
        results.Count.ShouldBe(1);
        results[0].RefId.ShouldBe(entry.ReferenceId);
        results[0].HolidayCalendarRefId.ShouldBe(cal.ReferenceId);

        // Deactivate calendar -> range query returns empty
        var deactivateHandler = new DeactivateHolidayCalendarCommandHandler(db);
        await deactivateHandler.Handle(new DeactivateHolidayCalendarCommand(cal.ReferenceId), CancellationToken.None);

        (await handler.Handle(
            new GetHolidaysInRangeQuery(cal.ReferenceId, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)),
            CancellationToken.None)).ShouldBeEmpty();

        // Re-activate then delete calendar -> child entries also soft-deleted and range returns empty
        var activateHandler = new ActivateHolidayCalendarCommandHandler(db);
        await activateHandler.Handle(new ActivateHolidayCalendarCommand(cal.ReferenceId), CancellationToken.None);
        var deleteHandler = new DeleteHolidayCalendarCommandHandler(db);
        await deleteHandler.Handle(new DeleteHolidayCalendarCommand(cal.ReferenceId), CancellationToken.None);

        (await handler.Handle(
            new GetHolidaysInRangeQuery(cal.ReferenceId, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)),
            CancellationToken.None)).ShouldBeEmpty();
        (await db.HolidayEntries
            .Where(e => e.HolidayCalendarId == cal.Id)
            .ToListAsync(CancellationToken.None)).ShouldBeEmpty();
    }
}
