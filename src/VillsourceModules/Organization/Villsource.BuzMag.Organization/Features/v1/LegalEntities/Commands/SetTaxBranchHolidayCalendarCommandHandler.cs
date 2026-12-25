using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;
using Villsource.BuzMag.Organization.Data;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class SetTaxBranchHolidayCalendarCommandHandler(
    OrganizationDbContext dbContext)
    : ICommandHandler<SetTaxBranchHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(
        SetTaxBranchHolidayCalendarCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string legalEntityRefId = command.LegalEntityRefId.Trim();
        string branchRefId = command.BranchRefId.Trim();

        var legalEntity = await dbContext.LegalEntities
                              .Include(e => e.Branches)
                              .FirstOrDefaultAsync(
                                  e => e.ReferenceId == legalEntityRefId,
                                  cancellationToken)
                              .ConfigureAwait(false)
                          ?? throw new NotFoundException($"Legal entity '{legalEntityRefId}' was not found.");

        if (!legalEntity.Branches.Any(b => b.ReferenceId == branchRefId && !b.IsDeleted))
        {
            throw new NotFoundException(
                $"Tax branch '{branchRefId}' was not found in legal entity '{legalEntityRefId}'.");
        }

        legalEntity.SetBranchHolidayCalendar(branchRefId, command.HolidayCalendarRefId);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return branchRefId;
    }
}
