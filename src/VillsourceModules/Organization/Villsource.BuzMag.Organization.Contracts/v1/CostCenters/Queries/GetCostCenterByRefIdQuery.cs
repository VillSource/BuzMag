using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Queries;

public sealed record GetCostCenterByRefIdQuery(string RefId) : IRequest<CostCenterDetailDto>;