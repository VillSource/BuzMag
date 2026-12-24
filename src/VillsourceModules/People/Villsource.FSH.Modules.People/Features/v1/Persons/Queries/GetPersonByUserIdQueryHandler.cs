using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Queries;

public sealed class GetPersonByUserIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonByUserIdQuery, PersonDetailDto>
{
    public async ValueTask<PersonDetailDto> Handle(GetPersonByUserIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .ApplySpecification(new GetPersonByUserIdSpec(request.UserId, request.IncludeSensitive))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"No person bound to user '{request.UserId}' was found.");

        return person.ToDetailDto(request.AsOfUtc, request.IncludeSensitive);
    }
}
