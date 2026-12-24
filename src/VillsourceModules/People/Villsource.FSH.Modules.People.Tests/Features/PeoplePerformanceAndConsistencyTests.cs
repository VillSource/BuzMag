using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Villsource.FSH.Modules.Organization.Contracts.Events;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Queries;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.Transactions;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Events;
using Villsource.FSH.Modules.People.Features.v1.Options.Queries;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Queries;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;
using Villsource.FSH.Modules.People.Tests.Helpers;

namespace Villsource.FSH.Modules.People.Tests.Features;

public sealed class PeoplePerformanceAndConsistencyTests
{
    private readonly PeopleTestContextFactory _factory = new();

    [Fact]
    public async Task SearchWorkRelationships_Should_BatchHydrate_PrimarySeat_And_AsOfStatus()
    {
        await using var db = _factory.CreatePeopleContext();
        var hireDate = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var transferDate = new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var p = Person.Create("Mr.", "สมชาย", "ทดสอบ", "Mr.", "Somchai", "Test", "s@example.com", effectiveFromUtc: hireDate);
        var wr = WorkRelationship.Hire(p.Id, p.ReferenceId, "LE-1", "EMP-01", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);
        wr.AssignPosition(p.ReferenceId, "OU-1", "POS-JR", "POS-JR", "Junior", PositionAssignmentType.Primary.Key, true, hireDate);
        wr.TransferPrimaryPosition(p.ReferenceId, "OU-2", "POS-SR", "POS-SR", "Senior", transferDate);
        wr.StartLeaveOfAbsence(p.ReferenceId, transferDate, "Leave");

        await db.Persons.AddAsync(p);
        await db.WorkRelationships.AddAsync(wr);
        await db.SaveChangesAsync();

        var handler = new SearchWorkRelationshipsQueryHandler(db);

        // Before transfer
        var before = await handler.Handle(new SearchWorkRelationshipsQuery { AsOfUtc = hireDate.AddDays(10) }, CancellationToken.None);
        var rowBefore = before.Items.ShouldHaveSingleItem();
        rowBefore.PrimaryPositionCode.ShouldBe("POS-JR");
        rowBefore.StatusAsOf.ShouldBe(WorkRelationshipStatus.Active.Key);

        // After transfer
        var after = await handler.Handle(new SearchWorkRelationshipsQuery { AsOfUtc = transferDate.AddDays(10) }, CancellationToken.None);
        var rowAfter = after.Items.ShouldHaveSingleItem();
        rowAfter.PrimaryPositionCode.ShouldBe("POS-SR");
        rowAfter.StatusAsOf.ShouldBe(WorkRelationshipStatus.LeaveOfAbsence.Key);
    }

    [Fact]
    public async Task OrganizationPositionSyncHandler_Should_Deduplicate_Mediator_Lookups_Per_Distinct_Position()
    {
        await using var db = _factory.CreatePeopleContext();
        var hireDate = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var p1 = Person.Create("Mr.", "A", "One", "Mr.", "A", "One", "a1@example.com", effectiveFromUtc: hireDate);
        var p2 = Person.Create("Ms.", "B", "Two", "Ms.", "B", "Two", "b2@example.com", effectiveFromUtc: hireDate);

        var wr1 = WorkRelationship.Hire(p1.Id, p1.ReferenceId, "LE-1", "EMP-1", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);
        var wr2 = WorkRelationship.Hire(p2.Id, p2.ReferenceId, "LE-1", "EMP-2", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);

        wr1.AssignPosition(p1.ReferenceId, "OU-OLD", "POS-SHARED", "POS-CODE", "Old Title", PositionAssignmentType.Primary.Key, true, hireDate);
        wr2.AssignPosition(p2.ReferenceId, "OU-OLD", "POS-SHARED", "POS-CODE", "Old Title", PositionAssignmentType.Secondary.Key, false, hireDate);

        await db.Persons.AddRangeAsync(p1, p2);
        await db.WorkRelationships.AddRangeAsync(wr1, wr2);
        await db.SaveChangesAsync();

        var mediator = Substitute.For<ISender>();
        mediator.Send(Arg.Any<GetPositionByRefIdQuery>(), Arg.Any<CancellationToken>())
            .Returns(new PositionDetailDto(
                "POS-SHARED", "LE-1", "LE-1", "LE-1", "OU-NEW",
                new PositionJobDto("J1", "SWE", "Engineer"),
                new PositionJobGradeDto("G1", "L3", "Senior", 3),
                null, null, null, "POS-CODE", "New Title", "New Title",
                null, null, null, null, 2, false, null, null, true, [], DateTimeOffset.UtcNow, null));

        var handler = new OrganizationPositionSyncHandler(db, mediator, NullLogger<OrganizationPositionSyncHandler>.Instance);
        await handler.HandleAsync(new PositionDeactivatedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, "tenant-people", "corr", "org", Guid.NewGuid(), Guid.NewGuid(), "POS-CODE"));

        // Must only invoke GetPositionByRefIdQuery ONCE for both assignments sharing POS-SHARED
        await mediator.Received(1).Send(
            Arg.Is<GetPositionByRefIdQuery>(q => q.RefId == "POS-SHARED"),
            Arg.Any<CancellationToken>());

        var updated = await db.PositionAssignments.ToListAsync();
        updated.ShouldAllBe(a => a.OrgUnitRefId == "OU-NEW" && a.PositionTitle == "New Title");
    }

    [Fact]
    public async Task EnumOptions_Unfiltered_Should_Return_Cached_Instance()
    {
        var handler = new GetWorkerTypeEnumOptionsQueryHandler();
        var first = await handler.Handle(new GetWorkerTypeEnumOptionsQuery(null), CancellationToken.None);
        var second = await handler.Handle(new GetWorkerTypeEnumOptionsQuery("   "), CancellationToken.None);
        ReferenceEquals(first, second).ShouldBeTrue();

        var filtered = await handler.Handle(new GetWorkerTypeEnumOptionsQuery("advisor"), CancellationToken.None);
        filtered.ShouldHaveSingleItem().Value.ShouldBe(WorkerType.Advisor.Key);
    }

    [Fact]
    public async Task PeopleEffectiveStateSyncJob_Should_Apply_Due_Scheduled_Transactions()
    {
        await using var db = _factory.CreatePeopleContext();
        var pastUtc = DateTimeOffset.UtcNow.AddDays(-5);

        var p = Person.Create("Mr.", "สมชาย", "ทดสอบ", "Mr.", "Somchai", "Test", "sync@example.com", effectiveFromUtc: pastUtc.AddDays(-10));
        var wr = WorkRelationship.Hire(p.Id, p.ReferenceId, "LE-1", "EMP-SYNC", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, pastUtc.AddDays(-10), currentClockUtc: pastUtc.AddDays(-10));
        var tx = WorkforceTransaction.Record(
            personId: p.Id,
            personRefId: p.ReferenceId,
            actionType: WorkforceActionType.LeaveStarted,
            summary: "Scheduled leave",
            effectiveDateUtc: pastUtc,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: "LE-1",
            recordedClockUtc: pastUtc.AddDays(-2)); // Recorded before effective date => SCHEDULED

        tx.LifecycleState.ShouldBe(TransactionLifecycleState.Scheduled.Key);

        await db.Persons.AddAsync(p);
        await db.WorkRelationships.AddAsync(wr);
        await db.WorkforceTransactions.AddAsync(tx);
        await db.SaveChangesAsync();

        var job = new PeopleEffectiveStateSyncJob(db, NullLogger<PeopleEffectiveStateSyncJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var reloaded = await db.WorkforceTransactions.FirstAsync(t => t.Id == tx.Id);
        reloaded.LifecycleState.ShouldBe(TransactionLifecycleState.Applied.Key);
    }
}
