using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Features.v1.Positions.Specifications;

namespace Villsource.BuzMag.Organization.Features.v1.Positions.Queries;

public sealed class SearchPositionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<SearchPositionsQuery, PagedResponse<PositionSummaryDto>>
{
    public async ValueTask<PagedResponse<PositionSummaryDto>> Handle(
        SearchPositionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.Positions
            .ApplySpecification(new SearchPositionsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken);
    }
}