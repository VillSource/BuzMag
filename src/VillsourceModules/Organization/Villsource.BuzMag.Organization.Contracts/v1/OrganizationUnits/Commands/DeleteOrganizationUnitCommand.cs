using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Commands;

public sealed record DeleteOrganizationUnitCommand(string RefId) : IRequest<string>;