namespace Villsource.BuzMag.Organization.Features.v1.Jobs.Endpoints;

internal sealed record UpdateJobRequest(
    string Code,
    string Name,
    string IntlName,
    string JobGradeRefId,
    string? FamilyRefId = null,
    string? Description = null);
