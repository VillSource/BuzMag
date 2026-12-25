using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Queries;

public sealed record GetOrganizationUnitTypeLookupsQuery(bool ActiveOnly = true)
    : IRequest<IReadOnlyList<OrganizationUnitTypeLookupDto>>;
