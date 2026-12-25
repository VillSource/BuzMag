using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.Jobs.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.Jobs.Queries;

public sealed record GetJobLookupsQuery(
    bool ActiveOnly = true,
    string? JobFamilyRefId = null) : IRequest<IReadOnlyList<JobLookupDto>>;