using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Queries;

public sealed record GetCostCenterFunctionTypesQuery : IRequest<IReadOnlyList<CostCenterFunctionTypeDto>>;