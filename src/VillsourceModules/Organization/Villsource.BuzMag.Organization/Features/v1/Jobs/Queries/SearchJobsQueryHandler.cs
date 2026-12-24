using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.Jobs.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.Jobs.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Features.v1.Jobs.Specifications;

namespace Villsource.BuzMag.Organization.Features.v1.Jobs;

public sealed class SearchJobsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<SearchJobsQuery, PagedResponse<JobSummaryDto>>
{
    public async ValueTask<PagedResponse<JobSummaryDto>> Handle(
        SearchJobsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.Jobs
            .ApplySpecification(new SearchJobsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken);
    }
}