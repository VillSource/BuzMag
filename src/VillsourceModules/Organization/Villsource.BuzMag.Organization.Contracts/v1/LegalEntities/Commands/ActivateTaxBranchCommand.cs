using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;

public sealed record ActivateTaxBranchCommand(
    string LegalEntityRefId,
    string RefId) : IRequest<string>;