namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Dtos;

public sealed record OrganizationUnitTypeLookupDto(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    int HierarchyLevel);
