using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;

public sealed record SetLegalEntityHolidayCalendarCommand(
    string LegalEntityRefId,
    string? HolidayCalendarRefId) : ICommand<string>;
