using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Commands;

public sealed record DeactivateOrganizationUnitTypeCommand(string RefId) : IRequest<Unit>;
