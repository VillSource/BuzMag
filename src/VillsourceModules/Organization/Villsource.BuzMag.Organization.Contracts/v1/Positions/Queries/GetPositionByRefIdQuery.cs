using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;

public sealed record GetPositionByRefIdQuery(string RefId) : IRequest<PositionDetailDto>;