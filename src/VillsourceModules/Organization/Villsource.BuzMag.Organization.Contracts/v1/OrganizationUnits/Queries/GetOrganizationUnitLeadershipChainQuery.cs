using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Queries;

public sealed record GetOrganizationUnitLeadershipChainQuery(string RefId) : IRequest<OrganizationUnitLeadershipChainDto>;