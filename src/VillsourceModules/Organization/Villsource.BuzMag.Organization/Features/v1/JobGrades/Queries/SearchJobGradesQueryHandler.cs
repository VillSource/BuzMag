using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Features.v1.JobGrades.Specifications;

namespace Villsource.BuzMag.Organization.Features.v1.JobGrades.Queries
{

    public sealed class SearchJobGradesQueryHandler(OrganizationDbContext dbContext)
        : IRequestHandler<SearchJobGradesQuery, PagedResponse<JobGradeSummaryDto>>
    {
        public async ValueTask<PagedResponse<JobGradeSummaryDto>> Handle(
            SearchJobGradesQuery request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            return await dbContext.JobGrades
                .ApplySpecification(new SearchJobGradesSpec(request))
                .ToPagedResponseAsync(request, cancellationToken);
        }
    }

}