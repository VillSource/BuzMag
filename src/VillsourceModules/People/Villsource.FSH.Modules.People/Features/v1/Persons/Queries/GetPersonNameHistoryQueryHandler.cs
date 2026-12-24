using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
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

        var pRef = request.PersonRefId.Trim();
        Guid? personId = await dbContext.Persons
            .AsNoTracking()
            .Where(p => p.ReferenceId == pRef)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!personId.HasValue)
        {
            throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");
        }

        return await dbContext.PersonNameHistories
            .ApplySpecification(new GetPersonNameHistorySpec(personId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
