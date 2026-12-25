using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.Persons.Mappers;
using Villsource.BuzMag.People.Features.v1.Persons.Specifications;

namespace Villsource.BuzMag.People.Features.v1.Persons.Queries;

public sealed class GetPersonByRefIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonByRefIdQuery, PersonDetailDto>
{
    public async ValueTask<PersonDetailDto> Handle(GetPersonByRefIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .ApplySpecification(new GetPersonByRefIdSpec(request.PersonRefId, request.IncludeSensitive))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        return person.ToDetailDto(request.AsOfUtc, request.IncludeSensitive);
    }
}
