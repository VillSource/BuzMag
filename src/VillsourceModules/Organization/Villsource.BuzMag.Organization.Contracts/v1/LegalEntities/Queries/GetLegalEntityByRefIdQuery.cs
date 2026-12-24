using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;

public sealed record GetLegalEntityByRefIdQuery(string RefId) : IRequest<LegalEntityDetailDto>;