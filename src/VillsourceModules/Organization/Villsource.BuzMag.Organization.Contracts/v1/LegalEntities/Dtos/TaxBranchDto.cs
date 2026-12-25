using Villsource.ObjectValue;

namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Dtos;

public sealed record TaxBranchDto(
    string RefId,
    string LegalEntityRefId,
    string BranchCode,
    bool IsHeadOffice,
    string Name,
    string InternationalName,
    string? TaxSubId,
    string? HolidayCalendarRefId,
    Address RegisteredAddress,
    bool IsActive,
    DateTimeOffset? RegisteredDate,
    DateTimeOffset? ClosedDate);