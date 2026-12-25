using FSH.Framework.Core.Domain;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.BuzMag.People.Domain.Transactions;
using Villsource.BuzMag.People.Domain.WorkRelationships;

namespace Villsource.BuzMag.People.Data;

public sealed partial class PeopleDbInitializer(
    PeopleDbContext dbContext,
    ISender mediator,
    ILogger<PeopleDbInitializer> logger) : IDbInitializer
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
        if (await dbContext.Persons.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        // Query seeded Organization LegalEntities and Positions via Contracts (zero runtime coupling!)
        var legalEntitiesPage = await mediator
            .Send(new SearchLegalEntitiesQuery { PageNumber = 1, PageSize = 20 }, cancellationToken)
            .ConfigureAwait(false);

        if (legalEntitiesPage.Items.Count == 0)
        {
            return;
        }

        var positionsPage = await mediator
            .Send(new SearchPositionsQuery { PageNumber = 1, PageSize = 50, IsActive = true }, cancellationToken)
            .ConfigureAwait(false);

        var holding = legalEntitiesPage.Items.FirstOrDefault(x => x.Code == "VILLSOURCE") ?? legalEntitiesPage.Items.First();
        var buzmag = legalEntitiesPage.Items.FirstOrDefault(x => x.Code == "BUZMAG");

        var hireDate = new DateTimeOffset(2025, 1, 15, 0, 0, 0, TimeSpan.Zero);

        var ceoPerson = Person.Create(
            title: "นาย",
            firstName: "อนิรุทธิ์",
            lastName: "วิลล์ซอร์ส",
            internationalTitle: "Mr.",
            internationalFirstName: "Anirut",
            internationalLastName: "Villsource",
            primaryWorkEmail: "anirut.ceo@villsource.example.com",
            nickname: "Anirut",
            gender: Gender.Male.Key,
            nationalityCode: "TH",
            effectiveFromUtc: hireDate);

        var ceoWr = WorkRelationship.Hire(
            personId: ceoPerson.Id,
            personRefId: ceoPerson.ReferenceId,
            legalEntityRefId: holding.RefId,
            workerCode: "VS-0001",
            workerType: WorkerType.Employee.Key,
            engagementCategory: EngagementCategory.FullTime.Key,
            hireDateUtc: hireDate,
            isPrimaryRelationship: true,
            reason: "Founding executive seed");

        var ceoPos = positionsPage.Items.FirstOrDefault(p => p.Code == "POS-VS-CEO");
        if (ceoPos is not null && ceoPos.OrgUnitRefId is not null)
        {
            ceoWr.AssignPosition(
                personRefId: ceoPerson.ReferenceId,
                orgUnitRefId: ceoPos.OrgUnitRefId,
                positionRefId: ceoPos.RefId,
                positionCode: ceoPos.Code,
                positionTitle: ceoPos.InternationalTitle,
                assignmentType: PositionAssignmentType.Primary.Key,
                isPrimary: true,
                effectiveFromUtc: hireDate,
                reason: "Founding CEO seat");
        }

        var txList = new List<WorkforceTransaction>
        {
            WorkforceTransaction.Record(
                personId: ceoPerson.Id,
                personRefId: ceoPerson.ReferenceId,
                actionType: WorkforceActionType.Hire,
                summary: "Seeded Group CEO work relationship",
                effectiveDateUtc: hireDate,
                workRelationshipId: ceoWr.Id,
                workRelationshipRefId: ceoWr.ReferenceId,
                legalEntityRefId: holding.RefId,
                sourceChannel: TransactionSourceChannel.SystemJob.Key)
        };

        var relationships = new List<WorkRelationship> { ceoWr };

        // Demonstrate multi-company advisor engagement on the same Person across sister LegalEntity
        if (buzmag is not null && buzmag.RefId != holding.RefId)
        {
            var advisorWr = WorkRelationship.Hire(
                personId: ceoPerson.Id,
                personRefId: ceoPerson.ReferenceId,
                legalEntityRefId: buzmag.RefId,
                workerCode: "BM-ADV-01",
                workerType: WorkerType.Advisor.Key,
                engagementCategory: EngagementCategory.Consulting.Key,
                hireDateUtc: hireDate,
                isPrimaryRelationship: false,
                reason: "Group executive board advisor");

            relationships.Add(advisorWr);
            txList.Add(WorkforceTransaction.Record(
                personId: ceoPerson.Id,
                personRefId: ceoPerson.ReferenceId,
                actionType: WorkforceActionType.Hire,
                summary: "Seeded subsidiary executive advisor engagement",
                effectiveDateUtc: hireDate,
                workRelationshipId: advisorWr.Id,
                workRelationshipRefId: advisorWr.ReferenceId,
                legalEntityRefId: buzmag.RefId,
                sourceChannel: TransactionSourceChannel.SystemJob.Key));
        }

        await dbContext.Persons.AddAsync(ceoPerson, cancellationToken).ConfigureAwait(false);
        await dbContext.WorkRelationships.AddRangeAsync(relationships, cancellationToken).ConfigureAwait(false);
        await dbContext.WorkforceTransactions.AddRangeAsync(txList, cancellationToken).ConfigureAwait(false);

        foreach (var entry in dbContext.ChangeTracker.Entries<IHasDomainEvents>())
        {
            entry.Entity.ClearDomainEvents();
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeededPeople(1, relationships.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied pending migrations for PeopleDbContext.")]
    private partial void LogMigrationsApplied();

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {PersonCount} person(s) and {RelationshipCount} work relationship(s) in PeopleDbContext.")]
    private partial void LogSeededPeople(int personCount, int relationshipCount);
}
