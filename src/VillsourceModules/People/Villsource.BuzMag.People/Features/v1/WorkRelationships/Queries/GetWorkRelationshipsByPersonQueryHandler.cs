using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.Persons.Specifications;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Mappers;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Specifications;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Queries;

public sealed class GetWorkRelationshipsByPersonQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkRelationshipsByPersonQuery, IReadOnlyList<WorkRelationshipSummaryDto>>
{
    public async ValueTask<IReadOnlyList<WorkRelationshipSummaryDto>> Handle(
        GetWorkRelationshipsByPersonQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var person = await dbContext.Persons
            .ApplySpecification(new GetPersonByRefIdSpec(request.PersonRefId, includeSensitive: false))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var relationships = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipsByPersonIdSpec(person.Id))
            .AsSplitQuery()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var nameSlice = person.GetNameSliceAsOf(utc);
        var fullName = nameSlice?.FullName ?? person.FullName;
        var intlName = nameSlice?.InternationalFullName ?? person.InternationalFullName;

        return relationships
            .Select(w => w.ToSummaryDto(person, fullName, intlName, utc))
            .ToList();
    }
}
