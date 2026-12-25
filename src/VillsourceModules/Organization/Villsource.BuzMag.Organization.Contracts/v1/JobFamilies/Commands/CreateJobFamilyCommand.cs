using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

public sealed record CreateJobFamilyCommand(
    string Code,
    string Name,
    string InternationalName,
    string? Description = null,
    bool IsActive = true) : IRequest<string>;
