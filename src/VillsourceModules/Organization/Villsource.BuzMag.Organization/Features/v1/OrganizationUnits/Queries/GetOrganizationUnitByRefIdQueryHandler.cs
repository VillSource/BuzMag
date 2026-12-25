using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Dtos;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Features.v1.OrganizationUnits.Specifications;

namespace Villsource.BuzMag.Organization.Features.v1.OrganizationUnits.Queries;

public sealed class GetOrganizationUnitByRefIdQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetOrganizationUnitByRefIdQuery, OrganizationUnitDetailDto>
{
    public async ValueTask<OrganizationUnitDetailDto> Handle(
        GetOrganizationUnitByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var spec = new GetOrganizationUnitByRefIdSpec(refId: request.RefId);
        var entity = await dbContext.OrganizationUnits
                         .ApplySpecification(specification: spec)
                         .AsSplitQuery()
                         .FirstOrDefaultAsync(cancellationToken: cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"OrganizationUnit '{request.RefId}' was not found.");

        return entity.ToDetailDto();
    }
}