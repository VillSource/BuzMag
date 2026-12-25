namespace Villsource.BuzMag.Organization.Features.v1.JobFamilies.Endpoints;

internal sealed record CreateJobFamilyRequest(
    string Code,
    string Name,
    string IntlName,
    string? Description = null,
    bool IsActive = true);
