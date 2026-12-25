using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Commands;

public sealed record ActivateOrganizationUnitTypeCommand(string RefId) : IRequest<Unit>;
