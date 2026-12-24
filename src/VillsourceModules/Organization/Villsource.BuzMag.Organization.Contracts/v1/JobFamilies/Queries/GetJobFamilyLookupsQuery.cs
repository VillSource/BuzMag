using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Queries;

public sealed record GetJobFamilyLookupsQuery(bool ActiveOnly = true)
    : IRequest<IReadOnlyList<JobFamilyLookupDto>>;
