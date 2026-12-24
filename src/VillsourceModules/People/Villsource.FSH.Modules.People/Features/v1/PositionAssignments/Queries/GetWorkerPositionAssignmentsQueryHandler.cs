using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Mappers;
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

        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipWithPositionAssignmentsSpec(request.WorkRelationshipRefId))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        var personRef = wr.Person?.ReferenceId ?? string.Empty;

        return wr.PositionAssignments
            .Where(a => !a.IsDeleted && (!request.ActiveOnlyAtAsOf || a.IsEffectiveAt(utc)))
            .OrderByDescending(a => a.IsPrimary)
            .ThenByDescending(a => a.EffectiveFrom)
            .Select(a => a.ToDto(wr.ReferenceId, personRef, utc))
            .ToList();
    }
}
