using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.CostAllocations.Mappers;
using Villsource.FSH.Modules.People.Features.v1.CostAllocations.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Queries;

public sealed class GetWorkerCostAllocationHistoryQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkerCostAllocationHistoryQuery, IReadOnlyList<CostAllocationScheduleDto>>
{
    public async ValueTask<IReadOnlyList<CostAllocationScheduleDto>> Handle(
        GetWorkerCostAllocationHistoryQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipWithCostAllocationsSpec(request.WorkRelationshipRefId))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        var personRef = wr.Person?.ReferenceId ?? string.Empty;

        return wr.CostAllocationSchedules
            .Where(s => !s.IsDeleted && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value > s.EffectiveFrom))
            .OrderByDescending(s => s.EffectiveFrom)
            .Select(s => s.ToDto(wr.ReferenceId, personRef, utc))
            .ToList();
    }
}
