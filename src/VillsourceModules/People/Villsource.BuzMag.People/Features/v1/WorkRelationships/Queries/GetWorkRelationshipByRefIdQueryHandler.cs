using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Mappers;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Specifications;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Queries;

public sealed class GetWorkRelationshipByRefIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkRelationshipByRefIdQuery, WorkRelationshipDetailDto>
{
    public async ValueTask<WorkRelationshipDetailDto> Handle(
        GetWorkRelationshipByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipByRefIdSpec(request.WorkRelationshipRefId))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        var person = wr.Person ?? throw new NotFoundException($"Person for work relationship '{wr.ReferenceId}' was not found.");
        return wr.ToDetailDto(person, utc);
    }
}
