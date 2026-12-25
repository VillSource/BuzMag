using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Features.v1.PositionDelegations.Specifications;

namespace Villsource.BuzMag.Organization.Features.v1.PositionDelegations.Queries;

public sealed class SearchPositionDelegationsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<SearchPositionDelegationsQuery, PagedResponse<PositionDelegationSummaryDto>>
{
    public async ValueTask<PagedResponse<PositionDelegationSummaryDto>> Handle(
        SearchPositionDelegationsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.PositionDelegations
            .ApplySpecification(new SearchPositionDelegationsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken);
    }
}