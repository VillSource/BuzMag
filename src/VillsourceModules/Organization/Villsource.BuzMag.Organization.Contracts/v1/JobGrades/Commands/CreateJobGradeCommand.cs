using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Commands;

public sealed record CreateJobGradeCommand(
    string Code,
    string Name,
    string InternationalName,
    int RankOrder,
    string? Description = null,
    string? JobLevelCategory = null,
    bool IsActive = true) : IRequest<string>;