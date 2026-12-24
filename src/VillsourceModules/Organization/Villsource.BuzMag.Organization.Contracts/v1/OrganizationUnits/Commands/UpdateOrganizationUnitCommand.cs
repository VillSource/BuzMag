using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Commands;

public sealed record UpdateOrganizationUnitCommand(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    string OrganizationUnitTypeRefId,
    string? Description = null,
    string? DefaultCostCenterRefId = null) : IRequest<string>;