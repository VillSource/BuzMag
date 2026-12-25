namespace Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Dtos;

public sealed record LegalEntityDetailDto(
    string RefId,
    string Code,
    string CountryCode,
    string LegalName,
    string InternationalName,
    string TaxId,
    string? RegistrationNumber,
    string BaseCurrency,
    int? FiscalYearStartMonth,
    string? TimeZoneId,
    string? HolidayCalendarRefId,
    CompanyProfileDto Profile,
    IReadOnlyList<TaxBranchDto> Branches,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);