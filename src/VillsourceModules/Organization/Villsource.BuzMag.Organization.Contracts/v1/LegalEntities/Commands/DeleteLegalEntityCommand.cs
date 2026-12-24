using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;

public sealed record DeleteLegalEntityCommand(string RefId) : IRequest<string>;