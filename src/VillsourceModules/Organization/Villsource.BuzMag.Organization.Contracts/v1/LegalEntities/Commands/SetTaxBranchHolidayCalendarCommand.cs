using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;

public sealed record SetTaxBranchHolidayCalendarCommand(
    string LegalEntityRefId,
    string BranchRefId,
    string? HolidayCalendarRefId) : ICommand<string>;
