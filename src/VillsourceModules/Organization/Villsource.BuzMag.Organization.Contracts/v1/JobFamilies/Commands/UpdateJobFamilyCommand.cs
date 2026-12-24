using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

public sealed record UpdateJobFamilyCommand(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    string? Description = null) : IRequest<string>;
