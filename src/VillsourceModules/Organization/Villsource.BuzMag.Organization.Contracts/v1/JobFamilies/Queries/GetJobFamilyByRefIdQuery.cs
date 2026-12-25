using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Queries;

public sealed record GetJobFamilyByRefIdQuery(string RefId) : IRequest<JobFamilyDetailDto>;
