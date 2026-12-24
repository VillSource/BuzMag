using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Queries;

public sealed class GetPersonNameHistoryQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonNameHistoryQuery, IReadOnlyList<PersonNameSliceDto>>
{
    public async ValueTask<IReadOnlyList<PersonNameSliceDto>> Handle(
        GetPersonNameHistoryQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .ApplySpecification(new GetPersonByRefIdSpec(request.PersonRefId, includeSensitive: false))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        return PersonMapper.MapNameHistory(person);
    }
}
