using FSH.Framework.Core.Exceptions;
using Mediator;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Queries;

public sealed class ResolveEffectiveWorkerCostingQueryHandler(IWorkerCostingResolver costingResolver)
    : IRequestHandler<ResolveEffectiveWorkerCostingQuery, WorkerEffectiveCostingDto>
{
    public async ValueTask<WorkerEffectiveCostingDto> Handle(
        ResolveEffectiveWorkerCostingQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await costingResolver
            .ResolveWorkerCostAllocationsAsync(request.WorkRelationshipRefId, request.AsOfUtc, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");
    }
}
