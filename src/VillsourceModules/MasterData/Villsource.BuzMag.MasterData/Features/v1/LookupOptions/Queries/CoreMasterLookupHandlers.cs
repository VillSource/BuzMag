using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Features.v1.Common;
using Villsource.BuzMag.MasterData.Features.v1.Currencies.Queries;
using Villsource.BuzMag.MasterData.Features.v1.Geography.Queries;
using Villsource.BuzMag.MasterData.Features.v1.Languages.Queries;
using Villsource.BuzMag.MasterData.Features.v1.TimeZones.Queries;
using Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Queries;

public sealed class GetCurrencyLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetCurrencyLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetCurrencyLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.Currencies.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = CurrencyMappings.SortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                x.Symbol,
                x.DecimalPlaces,
                RoundingModeKey = x.RoundingMode.Key,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, $"{x.Code} - {x.Name}", x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["symbol"] = x.Symbol,
                ["decimalPlaces"] = x.DecimalPlaces,
                ["roundingMode"] = x.RoundingModeKey,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetCurrencyLookupOptionsQueryValidator : AbstractValidator<GetCurrencyLookupOptionsQuery>
{
    public GetCurrencyLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetCountryLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetCountryLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetCountryLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.Countries.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.Alpha2Code)) { string a2 = request.Alpha2Code.Trim().ToUpperInvariant(); src = src.Where(x => x.Alpha2Code == a2); }
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Alpha2Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Alpha2Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = GeographyMappings.CountrySortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Alpha2Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Alpha2Code,
                x.Alpha3Code,
                x.Name,
                x.InternationalName,
                x.PhoneDialCode,
                x.DefaultCurrencyCode,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Alpha2Code, x.Name, x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["alpha2Code"] = x.Alpha2Code,
                ["alpha3Code"] = x.Alpha3Code,
                ["internationalName"] = x.InternationalName,
                ["phoneDialCode"] = x.PhoneDialCode ?? string.Empty,
                ["defaultCurrencyCode"] = x.DefaultCurrencyCode ?? string.Empty,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetCountryLookupOptionsQueryValidator : AbstractValidator<GetCountryLookupOptionsQuery>
{
    public GetCountryLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetRegionLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetRegionLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetRegionLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.Regions.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.CountryCode)) { string cc = request.CountryCode.Trim().ToUpperInvariant(); src = src.Where(x => x.Country!.Alpha2Code == cc); }
        if (!string.IsNullOrWhiteSpace(request.ParentRegionCode)) { string pc = request.ParentRegionCode.Trim().ToUpperInvariant(); src = src.Where(x => x.ParentRegion!.Code == pc); }
        if (!string.IsNullOrWhiteSpace(request.RegionType)) { var rt = RegionType.FromKey(request.RegionType); src = src.Where(x => x.RegionType == rt); }
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = GeographyMappings.RegionSortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                CountryCode = x.Country != null ? x.Country.Alpha2Code : string.Empty,
                RegionTypeKey = x.RegionType.Key,
                x.PostalCodePrefix,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, x.Name, x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["countryCode"] = x.CountryCode,
                ["regionType"] = x.RegionTypeKey,
                ["postalCodePrefix"] = x.PostalCodePrefix ?? string.Empty,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetRegionLookupOptionsQueryValidator : AbstractValidator<GetRegionLookupOptionsQuery>
{
    public GetRegionLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.RegionType).Must(RegionType.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.RegionType));
    }
}

public sealed class GetUnitOfMeasureLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetUnitOfMeasureLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetUnitOfMeasureLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.UnitsOfMeasure.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.Dimension)) { var dim = UomDimension.FromKey(request.Dimension); src = src.Where(x => x.Dimension == dim); }
        if (request.IsBaseUnit.HasValue) src = src.Where(x => x.IsBaseUnit == request.IsBaseUnit.Value);
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = UomMappings.UomSortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                x.Symbol,
                DimensionKey = x.Dimension.Key,
                x.DecimalPlaces,
                x.IsBaseUnit,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, $"{x.Code} ({x.Name})", x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["symbol"] = x.Symbol,
                ["dimension"] = x.DimensionKey,
                ["decimalPlaces"] = x.DecimalPlaces,
                ["isBaseUnit"] = x.IsBaseUnit,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetUnitOfMeasureLookupOptionsQueryValidator : AbstractValidator<GetUnitOfMeasureLookupOptionsQuery>
{
    public GetUnitOfMeasureLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.Dimension).Must(UomDimension.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.Dimension));
    }
}

public sealed class GetLanguageLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetLanguageLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetLanguageLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.Languages.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (request.IsRightToLeft.HasValue) src = src.Where(x => x.IsRightToLeft == request.IsRightToLeft.Value);
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = LanguageMappings.SortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                x.NativeName,
                x.IsRightToLeft,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, $"{x.Code} - {x.Name}", x.NativeName ?? x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["nativeName"] = x.NativeName ?? string.Empty,
                ["isRightToLeft"] = x.IsRightToLeft,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetLanguageLookupOptionsQueryValidator : AbstractValidator<GetLanguageLookupOptionsQuery>
{
    public GetLanguageLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetTimeZoneLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetTimeZoneLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetTimeZoneLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.TimeZones.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (request.SupportsDaylightSaving.HasValue) src = src.Where(x => x.SupportsDaylightSaving == request.SupportsDaylightSaving.Value);
        if (request.BaseUtcOffsetMinutes.HasValue) src = src.Where(x => x.BaseUtcOffsetMinutes == request.BaseUtcOffsetMinutes.Value);
        if (!string.IsNullOrWhiteSpace(request.CountryCode))
        {
            string cc = request.CountryCode.Trim().ToUpperInvariant();
            src = src.Where(x => x.CountryCode == cc);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x =>
                    EF.Functions.ILike(x.Code, $"%{kw}%")
                    || EF.Functions.ILike(x.Name, $"%{kw}%")
                    || EF.Functions.ILike(x.InternationalName, $"%{kw}%")
                    || (x.WindowsId != null && EF.Functions.ILike(x.WindowsId, $"%{kw}%"))
                    || EF.Functions.ILike(x.UtcOffsetLabel, $"%{kw}%")
                    || (x.StandardAbbreviation != null && EF.Functions.ILike(x.StandardAbbreviation, $"%{kw}%"))
                    || (x.CountryCode != null && EF.Functions.ILike(x.CountryCode, $"%{kw}%")))
                : src.Where(x =>
                    x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || (x.WindowsId != null && x.WindowsId.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    || x.UtcOffsetLabel.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || (x.StandardAbbreviation != null && x.StandardAbbreviation.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    || (x.CountryCode != null && x.CountryCode.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = TimeZoneMappings.SortMap.Apply(
            src,
            request.Sort,
            s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.BaseUtcOffsetMinutes).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.WindowsId,
                x.CountryCode,
                x.Name,
                x.InternationalName,
                x.StandardAbbreviation,
                x.DaylightAbbreviation,
                x.BaseUtcOffsetMinutes,
                x.UtcOffsetLabel,
                x.SupportsDaylightSaving,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code,
            $"{x.Code} ({x.UtcOffsetLabel}) - {x.Name}",
            x.InternationalName,
            !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["windowsId"] = x.WindowsId ?? string.Empty,
                ["countryCode"] = x.CountryCode ?? string.Empty,
                ["internationalName"] = x.InternationalName,
                ["standardAbbreviation"] = x.StandardAbbreviation ?? string.Empty,
                ["daylightAbbreviation"] = x.DaylightAbbreviation ?? string.Empty,
                ["baseUtcOffsetMinutes"] = x.BaseUtcOffsetMinutes,
                ["utcOffsetLabel"] = x.UtcOffsetLabel,
                ["supportsDaylightSaving"] = x.SupportsDaylightSaving,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetTimeZoneLookupOptionsQueryValidator : AbstractValidator<GetTimeZoneLookupOptionsQuery>
{
    public GetTimeZoneLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.BaseUtcOffsetMinutes).InclusiveBetween(-720, 840)
            .When(x => x.BaseUtcOffsetMinutes.HasValue);
    }
}
