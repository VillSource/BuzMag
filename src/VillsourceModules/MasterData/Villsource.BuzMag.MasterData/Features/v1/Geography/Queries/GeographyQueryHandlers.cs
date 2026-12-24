using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Geography;
using Villsource.BuzMag.MasterData.Contracts.v1.Geography;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.Geography.Queries;

internal static class GeographyMappings
{
    internal static readonly SortColumnMap<Country> CountrySortMap = new SortColumnMap<Country>()
        .Add("alpha2Code", c => c.Alpha2Code)
        .Add("alpha3Code", c => c.Alpha3Code)
        .Add("name", c => c.Name)
        .Add("internationalName", c => c.InternationalName)
        .Add("sortOrder", c => c.SortOrder)
        .Add("isActive", c => c.IsActive);

    internal static readonly SortColumnMap<Region> RegionSortMap = new SortColumnMap<Region>()
        .Add("code", r => r.Code)
        .Add("name", r => r.Name)
        .Add("internationalName", r => r.InternationalName)
        .Add("regionType", r => r.RegionType)
        .Add("sortOrder", r => r.SortOrder)
        .Add("isActive", r => r.IsActive);

    internal static CountryDto ToDto(Country c) => new(
        c.Alpha2Code, c.Alpha3Code, c.NumericCode, c.Name, c.InternationalName,
        c.PhoneDialCode, c.DefaultCurrencyCode, c.PostalCodeRegex, c.AddressFormatTemplate,
        c.SortOrder, c.IsSystemSeeded, c.IsActive);
}

public sealed class GetCountryByCodeQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetCountryByCodeQuery, CountryDto>
{
    public async ValueTask<CountryDto> Handle(GetCountryByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var e = await dbContext.Countries.AsNoTracking().FirstOrDefaultAsync(c => c.Alpha2Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Country '{code}' was not found.");
        return GeographyMappings.ToDto(e);
    }
}

public sealed class SearchCountriesQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchCountriesQuery, PagedResponse<CountryDto>>
{
    public async ValueTask<PagedResponse<CountryDto>> Handle(SearchCountriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.Countries.AsNoTracking().AsQueryable();
        if (query.IsActive.HasValue) src = src.Where(c => c.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(c => EF.Functions.ILike(c.Alpha2Code, $"%{kw}%") || EF.Functions.ILike(c.Name, $"%{kw}%") || EF.Functions.ILike(c.InternationalName, $"%{kw}%"))
                : src.Where(c => c.Alpha2Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || c.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = GeographyMappings.CountrySortMap.Apply(src, query.Sort, s => s.OrderBy(c => c.SortOrder).ThenBy(c => c.Alpha2Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);
        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(GeographyMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchCountriesQueryValidator : AbstractValidator<SearchCountriesQuery>
{
    public SearchCountriesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetRegionByCodeQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetRegionByCodeQuery, RegionDto>
{
    public async ValueTask<RegionDto> Handle(GetRegionByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var dto = await dbContext.Regions.AsNoTracking()
            .Where(r => r.Code == code)
            .Select(r => new RegionDto(
                r.Code,
                r.Country != null ? r.Country.Alpha2Code : string.Empty,
                r.ParentRegion != null ? r.ParentRegion.Code : null,
                r.Name,
                r.InternationalName,
                r.RegionType.Key,
                r.PostalCodePrefix,
                r.SortOrder,
                r.IsSystemSeeded,
                r.IsActive))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Region '{code}' was not found.");
        return dto;
    }
}

public sealed class GetRegionsByCountryQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetRegionsByCountryQuery, IReadOnlyList<RegionDto>>
{
    public async ValueTask<IReadOnlyList<RegionDto>> Handle(GetRegionsByCountryQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string countryCode = query.CountryCode.Trim().ToUpperInvariant();
        var src = dbContext.Regions.AsNoTracking().Where(r => r.Country!.Alpha2Code == countryCode);
        if (query.IsActive.HasValue) src = src.Where(r => r.IsActive == query.IsActive.Value);
        return await src
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Code)
            .Select(r => new RegionDto(
                r.Code,
                r.Country != null ? r.Country.Alpha2Code : string.Empty,
                r.ParentRegion != null ? r.ParentRegion.Code : null,
                r.Name,
                r.InternationalName,
                r.RegionType.Key,
                r.PostalCodePrefix,
                r.SortOrder,
                r.IsSystemSeeded,
                r.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class SearchRegionsQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchRegionsQuery, PagedResponse<RegionDto>>
{
    public async ValueTask<PagedResponse<RegionDto>> Handle(SearchRegionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.Regions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.CountryCode))
        {
            string cc = query.CountryCode.Trim().ToUpperInvariant();
            src = src.Where(r => r.Country!.Alpha2Code == cc);
        }

        if (!string.IsNullOrWhiteSpace(query.RegionType)) { var rt = RegionType.FromKey(query.RegionType); src = src.Where(r => r.RegionType == rt); }
        if (query.IsActive.HasValue) src = src.Where(r => r.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(r => EF.Functions.ILike(r.Code, $"%{kw}%") || EF.Functions.ILike(r.Name, $"%{kw}%") || EF.Functions.ILike(r.InternationalName, $"%{kw}%"))
                : src.Where(r => r.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || r.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || r.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = GeographyMappings.RegionSortMap.Apply(src, query.Sort, s => s.OrderBy(r => r.SortOrder).ThenBy(r => r.Code));
        var items = await ordered
            .Skip((page - 1) * size).Take(size)
            .Select(r => new RegionDto(
                r.Code,
                r.Country != null ? r.Country.Alpha2Code : string.Empty,
                r.ParentRegion != null ? r.ParentRegion.Code : null,
                r.Name,
                r.InternationalName,
                r.RegionType.Key,
                r.PostalCodePrefix,
                r.SortOrder,
                r.IsSystemSeeded,
                r.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(items, page, size, total);
    }
}

public sealed class SearchRegionsQueryValidator : AbstractValidator<SearchRegionsQuery>
{
    public SearchRegionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.RegionType).Must(RegionType.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.RegionType));
    }
}
