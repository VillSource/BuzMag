using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.Jobs.Commands;

public sealed record UpdateJobCommand(
    string RefId,
    string Code,
    string Name,
    string InternationalName,
    string DefaultJobGradeRefId,
    string? JobFamilyRefId = null,
    string? Description = null) : IRequest<string>;