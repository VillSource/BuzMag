using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Commands;

public sealed record UpdateOrganizationUnitTypeCommand(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    int HierarchyLevel,
    string? Description = null) : IRequest<string>;
