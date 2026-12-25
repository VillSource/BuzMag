namespace Villsource.BuzMag.MasterData.Contracts.Dtos.Geography;

public sealed record CountryDto(
    string Alpha2Code,
    string Alpha3Code,
    string? NumericCode,
    string Name,
    string InternationalName,
    string? PhoneDialCode,
    string? DefaultCurrencyCode,
    string? PostalCodeRegex,
    string? AddressFormatTemplate,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);

public sealed record RegionDto(
    string Code,
    string CountryAlpha2Code,
    string? ParentRegionCode,
    string Name,
    string InternationalName,
    string RegionType,
    string? PostalCodePrefix,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);
