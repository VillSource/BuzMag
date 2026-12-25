using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Commands;

public sealed record MoveOrganizationUnitCommand(
    string RefId,
    string? NewParentRefId) : IRequest<string>;