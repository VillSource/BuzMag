using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.BuzMag.Organization.Data;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class ResolveOrganizationHolidayCalendarQueryHandler(
    OrganizationDbContext dbContext)
    : IQueryHandler<ResolveOrganizationHolidayCalendarQuery, OrganizationHolidayCalendarDto>
{
    public async ValueTask<OrganizationHolidayCalendarDto> Handle(
        ResolveOrganizationHolidayCalendarQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string legalEntityRefId = query.LegalEntityRefId.Trim();
        var legalEntity = await dbContext.LegalEntities
            .AsNoTracking()
            .Where(e => e.ReferenceId == legalEntityRefId && !e.IsDeleted)
            .Select(e => new { e.Id, e.ReferenceId, e.HolidayCalendarRefId })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (legalEntity is null)
        {
            return new OrganizationHolidayCalendarDto(null, null, null, null, null);
        }

        string? branchRefId = null;
        string? branchCalendarRefId = null;

        if (!string.IsNullOrWhiteSpace(query.TaxBranchRefId))
        {
            string requestedBranchRefId = query.TaxBranchRefId.Trim();
            var branch = await dbContext.TaxBranches
                .AsNoTracking()
                .Where(b => b.LegalEntityId == legalEntity.Id && b.ReferenceId == requestedBranchRefId && !b.IsDeleted)
                .Select(b => new { b.ReferenceId, b.HolidayCalendarRefId })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (branch is not null)
            {
                branchRefId = branch.ReferenceId;
                branchCalendarRefId = branch.HolidayCalendarRefId;
            }
        }

        string? effectiveCalendarRefId = branchCalendarRefId ?? legalEntity.HolidayCalendarRefId;

        return new OrganizationHolidayCalendarDto(
            EffectiveHolidayCalendarRefId: effectiveCalendarRefId,
            BranchHolidayCalendarRefId: branchCalendarRefId,
            LegalEntityHolidayCalendarRefId: legalEntity.HolidayCalendarRefId,
            TaxBranchRefId: branchRefId,
            LegalEntityRefId: legalEntity.ReferenceId);
    }
}
