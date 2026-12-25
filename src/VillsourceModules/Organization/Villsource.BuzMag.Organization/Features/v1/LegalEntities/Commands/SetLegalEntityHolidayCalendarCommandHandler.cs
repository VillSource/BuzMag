using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;
using Villsource.BuzMag.Organization.Data;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class SetLegalEntityHolidayCalendarCommandHandler(
    OrganizationDbContext dbContext)
    : ICommandHandler<SetLegalEntityHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(
        SetLegalEntityHolidayCalendarCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string legalEntityRefId = command.LegalEntityRefId.Trim();
        var legalEntity = await dbContext.LegalEntities
                              .FirstOrDefaultAsync(
                                  e => e.ReferenceId == legalEntityRefId,
                                  cancellationToken)
                              .ConfigureAwait(false)
                          ?? throw new NotFoundException($"Legal entity '{legalEntityRefId}' was not found.");

        legalEntity.SetHolidayCalendar(command.HolidayCalendarRefId);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return legalEntity.ReferenceId;
    }
}
