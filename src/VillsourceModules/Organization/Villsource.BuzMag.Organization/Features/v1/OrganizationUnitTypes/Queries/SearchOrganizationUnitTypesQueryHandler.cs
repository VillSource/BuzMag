using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Features.v1.OrganizationUnitTypes.Specifications;

namespace Villsource.BuzMag.Organization.Features.v1.OrganizationUnitTypes.Queries;

public sealed class SearchOrganizationUnitTypesQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<SearchOrganizationUnitTypesQuery, PagedResponse<OrganizationUnitTypeSummaryDto>>
{
    public async ValueTask<PagedResponse<OrganizationUnitTypeSummaryDto>> Handle(
        SearchOrganizationUnitTypesQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.OrganizationUnitTypes
            .ApplySpecification(new SearchOrganizationUnitTypesSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}
