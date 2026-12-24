using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Queries;

public sealed record GetJobGradeLookupsQuery(bool ActiveOnly = true)
    : IRequest<IReadOnlyList<JobGradeLookupDto>>;