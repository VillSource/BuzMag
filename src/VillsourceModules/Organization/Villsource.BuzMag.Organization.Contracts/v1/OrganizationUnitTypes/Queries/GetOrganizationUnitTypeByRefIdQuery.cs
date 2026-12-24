using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Queries;

public sealed record GetOrganizationUnitTypeByRefIdQuery(string RefId) : IRequest<OrganizationUnitTypeDetailDto>;
