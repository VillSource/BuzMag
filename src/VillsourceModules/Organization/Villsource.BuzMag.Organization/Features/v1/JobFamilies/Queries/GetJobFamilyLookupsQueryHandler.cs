using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Queries;
using Villsource.BuzMag.Organization.Data;

namespace Villsource.BuzMag.Organization.Features.v1.JobFamilies.Queries;

public sealed class GetJobFamilyLookupsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetJobFamilyLookupsQuery, IReadOnlyList<JobFamilyLookupDto>>
{
    public async ValueTask<IReadOnlyList<JobFamilyLookupDto>> Handle(
        GetJobFamilyLookupsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var query = dbContext.JobFamilies.AsNoTracking();
        if (request.ActiveOnly)
        {
            query = query.Where(f => f.IsActive);
        }

        return await query
            .OrderBy(f => f.Code)
            .Select(f => new JobFamilyLookupDto(
                f.ReferenceId,
                f.Code,
                f.Name,
                f.InternationalName))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
