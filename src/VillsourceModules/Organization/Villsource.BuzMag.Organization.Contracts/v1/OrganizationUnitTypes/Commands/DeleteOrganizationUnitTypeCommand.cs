using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Commands;

public sealed record DeleteOrganizationUnitTypeCommand(string RefId) : IRequest<Unit>;
