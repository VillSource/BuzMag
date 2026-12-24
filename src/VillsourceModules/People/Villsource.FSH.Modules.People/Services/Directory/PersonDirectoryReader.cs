using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;
using Villsource.FSH.Modules.People.Services.Directory.Specifications;

namespace Villsource.FSH.Modules.People.Services.Directory;

internal sealed class PersonDirectoryReader(PeopleDbContext dbContext)
{
    public async Task<PersonDirectoryDto?> GetPersonByRefIdAsync(
        string personRefId,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(personRefId)) return null;
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var person = await dbContext.Persons
            .ApplySpecification(new GetPersonByRefIdSpec(personRefId, includeSensitive: false))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return person is null
            ? null
            : await BuildPersonDirectoryDtoAsync(person, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<PersonDirectoryDto?> GetPersonByUserIdAsync(
        string userId,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var person = await dbContext.Persons
            .ApplySpecification(new GetPersonByUserIdSpec(userId, includeSensitive: false))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return person is null
            ? null
            : await BuildPersonDirectoryDtoAsync(person, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WorkerDirectoryDto?> GetWorkerByRefIdAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(workRelationshipRefId)) return null;
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkerDirectoryByRefIdSpec(workRelationshipRefId))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return wr?.Person is null ? null : wr.ToWorkerDirectoryDto(wr.Person, utc);
    }

    public async Task<WorkerDirectoryDto?> GetWorkerByCodeAsync(
        string legalEntityRefId,
        string workerCode,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(legalEntityRefId) || string.IsNullOrWhiteSpace(workerCode))
        {
            return null;
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkerDirectoryByCodeSpec(legalEntityRefId, workerCode))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return wr?.Person is null ? null : wr.ToWorkerDirectoryDto(wr.Person, utc);
    }

    private async Task<PersonDirectoryDto> BuildPersonDirectoryDtoAsync(
        Person person,
        DateTimeOffset utc,
        CancellationToken cancellationToken)
    {
        var relationships = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipsByPersonIdSpec(person.Id))
            .AsSplitQuery()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var activeRelSummaries = new List<WorkerRelationshipSummaryDto>();
        foreach (var wr in relationships.OrderByDescending(w => w.IsPrimaryRelationship).ThenBy(w => w.HireDate))
        {
            var statusAsOf = wr.GetStatusAsOf(utc);
            if (!WorkRelationshipStatus.FromKey(statusAsOf).IsOperational)
            {
                continue;
            }

            var primarySeat = wr.GetPrimaryPositionAsOf(utc);
            activeRelSummaries.Add(wr.ToRelationshipSummaryDto(statusAsOf, primarySeat));
        }

        var primarySeatOverall = activeRelSummaries
            .FirstOrDefault(r => r.IsPrimaryRelationship && r.PrimarySeat is not null)?.PrimarySeat
            ?? activeRelSummaries.FirstOrDefault(r => r.PrimarySeat is not null)?.PrimarySeat;

        return person.ToPersonDirectoryDto(utc, activeRelSummaries, primarySeatOverall);
    }
}
