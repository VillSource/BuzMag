using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Geography;

namespace Villsource.BuzMag.MasterData.Contracts.v1.Geography;

public sealed record GetCountryByCodeQuery(string Code) : IQuery<CountryDto>;

public sealed record SearchCountriesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<CountryDto>>;

public sealed record CreateRegionCommand(
    string CountryCode,
    string Code,
    string Name,
    string InternationalName,
    string RegionType = "PROVINCE",
    string? ParentRegionCode = null,
    string? PostalCodePrefix = null,
    int SortOrder = 0,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdateRegionCommand(
    string Code,
    string Name,
    string InternationalName,
    string RegionType = "PROVINCE",
    string? ParentRegionCode = null,
    string? PostalCodePrefix = null,
    int SortOrder = 0) : ICommand<string>;

public sealed record ActivateRegionCommand(string Code) : ICommand<string>;
public sealed record DeactivateRegionCommand(string Code) : ICommand<string>;
public sealed record DeleteRegionCommand(string Code) : ICommand<string>;

public sealed record GetRegionByCodeQuery(string Code) : IQuery<RegionDto>;
public sealed record GetRegionsByCountryQuery(string CountryCode, bool? IsActive = true) : IQuery<IReadOnlyList<RegionDto>>;

public sealed record SearchRegionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? CountryCode = null,
    string? RegionType = null,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<RegionDto>>;
