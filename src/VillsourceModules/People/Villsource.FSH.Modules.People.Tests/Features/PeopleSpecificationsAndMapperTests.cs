using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.Options.Queries;
using Villsource.FSH.Modules.People.Features.v1.Persons.Queries;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Queries;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Queries;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;
using Villsource.FSH.Modules.People.Tests.Helpers;
using NSubstitute;

namespace Villsource.FSH.Modules.People.Tests.Features;

public sealed class PeopleSpecificationsAndMapperTests
{
    private readonly PeopleTestContextFactory _factory = new();

    [Fact]
    public async Task SearchSpecs_And_LookupSpecs_Should_Filter_And_Map_Via_Mapperly()
    {
        await using var db = _factory.CreatePeopleContext();
        var hireDate = new DateTimeOffset(2025, 1, 15, 0, 0, 0, TimeSpan.Zero);

        var alice = Person.Create("Ms.", "อลิซ", "ใจดี", "Ms.", "Alice", "Jaidee", "alice@example.com", effectiveFromUtc: hireDate);
        var bob = Person.Create("Mr.", "บ็อบ", "รักเรียน", "Mr.", "Bob", "Rakrian", "bob@example.com", effectiveFromUtc: hireDate);

        var wrAlice = WorkRelationship.Hire(
            alice.Id, alice.ReferenceId, "LE-A", "EMP-01",
            WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);
        wrAlice.AssignPosition(alice.ReferenceId, "OU-ENG", "POS-01", "POS-01", "Engineer", PositionAssignmentType.Primary.Key, true, hireDate);

        var wrBob = WorkRelationship.Hire(
            bob.Id, bob.ReferenceId, "LE-B", "ADV-01",
            WorkerType.Advisor.Key, EngagementCategory.Consulting.Key, hireDate, currentClockUtc: hireDate);

        await db.Persons.AddRangeAsync(alice, bob);
        await db.WorkRelationships.AddRangeAsync(wrAlice, wrBob);

        var recorder = new WorkforceTransactionRecorder(db);
        recorder.CreateEntry(alice.Id, alice.ReferenceId, WorkforceActionType.Hire, "Hired Alice", hireDate, wrAlice.Id, wrAlice.ReferenceId, "LE-A");
        recorder.CreateEntry(bob.Id, bob.ReferenceId, WorkforceActionType.Hire, "Hired Bob", hireDate, wrBob.Id, wrBob.ReferenceId, "LE-B");

        await db.SaveChangesAsync();

        // SearchPersonsQuery with LegalEntityRefId + ActiveRelationshipCount hydration
        var personsPage = await new SearchPersonsQueryHandler(db).Handle(
            new SearchPersonsQuery { LegalEntityRefId = "LE-A", PageNumber = 1, PageSize = 10 },
            CancellationToken.None);
        var singlePerson = personsPage.Items.ShouldHaveSingleItem();
        singlePerson.ReferenceId.ShouldBe(alice.ReferenceId);
        singlePerson.ActiveRelationshipCount.ShouldBe(1);

        // SearchPersonsQuery with non-matching LegalEntityRefId short-circuits cleanly
        var emptyPersons = await new SearchPersonsQueryHandler(db).Handle(
            new SearchPersonsQuery { LegalEntityRefId = "LE-NONE", PageNumber = 1, PageSize = 10 },
            CancellationToken.None);
        emptyPersons.Items.ShouldBeEmpty();
        emptyPersons.TotalCount.ShouldBe(0);

        // SearchWorkRelationshipsQuery with Keyword + OrgUnitRefId
        var wrPage = await new SearchWorkRelationshipsQueryHandler(db).Handle(
            new SearchWorkRelationshipsQuery { OrgUnitRefId = "OU-ENG", Keyword = "alice", PageNumber = 1, PageSize = 10 },
            CancellationToken.None);
        wrPage.Items.ShouldHaveSingleItem().WorkerCode.ShouldBe("EMP-01");

        // Lookup option specs mapped via Mapperly
        var personOptions = await new GetPersonLookupOptionsQueryHandler(db).Handle(
            new GetPersonLookupOptionsQuery { Keyword = "Alice", PageNumber = 1, PageSize = 10 },
            CancellationToken.None);
        var pOpt = personOptions.Items.ShouldHaveSingleItem();
        pOpt.Value.ShouldBe(alice.ReferenceId);
        pOpt.Disable.ShouldBeFalse();
        pOpt.Metadata.ShouldNotBeNull();
        pOpt.Metadata!["localName"].ShouldBe("Ms. อลิซ ใจดี");

        var workerOptions = await new GetWorkerLookupOptionsQueryHandler(db).Handle(
            new GetWorkerLookupOptionsQuery { LegalEntityRefId = "LE-B", PageNumber = 1, PageSize = 10 },
            CancellationToken.None);
        var wOpt = workerOptions.Items.ShouldHaveSingleItem();
        wOpt.Value.ShouldBe(wrBob.ReferenceId);
        wOpt.Metadata!["personRefId"].ShouldBe(bob.ReferenceId);

        // Transactions search spec
        var txPage = await new SearchWorkforceTransactionsQueryHandler(db).Handle(
            new SearchWorkforceTransactionsQuery { PersonRefId = alice.ReferenceId, PageNumber = 1, PageSize = 10 },
            CancellationToken.None);
        txPage.Items.ShouldHaveSingleItem().Summary.ShouldBe("Hired Alice");
    }

    [Fact]
    public async Task WorkRelationship_StatusTransition_Handlers_Should_Transition_Via_Shared_Helper()
    {
        await using var db = _factory.CreatePeopleContext();
        var hireDate = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var person = Person.Create("Mr.", "สมชาย", "ทดสอบ", "Mr.", "Somchai", "Test", "somchai@example.com", effectiveFromUtc: hireDate);
        var wr = WorkRelationship.Hire(
            person.Id, person.ReferenceId, "LE-1", "EMP-99",
            WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);

        await db.Persons.AddAsync(person);
        await db.WorkRelationships.AddAsync(wr);
        await db.SaveChangesAsync();

        var loader = new WorkRelationshipAggregateLoader(db);
        var recorder = new WorkforceTransactionRecorder(db);
        var syncJob = Substitute.For<IPeopleEffectiveStateSyncJob>();

        await new StartLeaveOfAbsenceCommandHandler(db, loader, recorder, syncJob)
            .Handle(new StartLeaveOfAbsenceCommand(wr.ReferenceId, hireDate.AddMonths(1), "Sabbatical"), CancellationToken.None);
        (await new GetWorkRelationshipByRefIdQueryHandler(db)
            .Handle(new GetWorkRelationshipByRefIdQuery(wr.ReferenceId, hireDate.AddMonths(1).AddDays(1)), CancellationToken.None))
            .StatusAsOf.ShouldBe(WorkRelationshipStatus.LeaveOfAbsence.Key);

        await new ReturnFromLeaveCommandHandler(db, loader, recorder, syncJob)
            .Handle(new ReturnFromLeaveCommand(wr.ReferenceId, hireDate.AddMonths(2), "Back"), CancellationToken.None);
        (await new GetWorkRelationshipByRefIdQueryHandler(db)
            .Handle(new GetWorkRelationshipByRefIdQuery(wr.ReferenceId, hireDate.AddMonths(2).AddDays(1)), CancellationToken.None))
            .StatusAsOf.ShouldBe(WorkRelationshipStatus.Active.Key);
    }
}
