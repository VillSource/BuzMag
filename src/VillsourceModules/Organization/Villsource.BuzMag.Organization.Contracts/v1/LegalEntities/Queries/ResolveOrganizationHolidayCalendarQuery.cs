using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;

public sealed record OrganizationHolidayCalendarDto(
    string? EffectiveHolidayCalendarRefId,
    string? BranchHolidayCalendarRefId,
    string? LegalEntityHolidayCalendarRefId,
    string? TaxBranchRefId,
    string? LegalEntityRefId);

public sealed record ResolveOrganizationHolidayCalendarQuery(
    string LegalEntityRefId,
    string? TaxBranchRefId = null) : IQuery<OrganizationHolidayCalendarDto>;
