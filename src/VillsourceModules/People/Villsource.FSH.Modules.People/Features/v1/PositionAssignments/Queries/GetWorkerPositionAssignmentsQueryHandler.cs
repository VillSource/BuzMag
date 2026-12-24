using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Queries;

public sealed class GetWorkerPositionAssignmentsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkerPositionAssignmentsQuery, IReadOnlyList<PositionAssignmentDto>>
{
    public async ValueTask<IReadOnlyList<PositionAssignmentDto>> Handle(
        GetWorkerPositionAssignmentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var wrRef = request.WorkRelationshipRefId.Trim();

        var owner = await dbContext.WorkRelationships
            .AsNoTracking()
            .Where(w => w.ReferenceId == wrRef)
            .Select(w => new
            {
                w.Id,
                w.ReferenceId,
                PersonRefId = w.Person != null ? w.Person.ReferenceId : string.Empty
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        return await dbContext.PositionAssignments
            .ApplySpecification(new GetPositionAssignmentsByWorkRelationshipIdSpec(
                owner.Id,
                owner.ReferenceId,
                owner.PersonRefId,
                request.ActiveOnlyAtAsOf,
                utc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
