using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Commands;

public sealed record CreateOrganizationUnitTypeCommand(
    string Code,
    string Name,
    string InternationalName,
    int HierarchyLevel,
    string? Description = null,
    bool IsActive = true) : IRequest<string>;
