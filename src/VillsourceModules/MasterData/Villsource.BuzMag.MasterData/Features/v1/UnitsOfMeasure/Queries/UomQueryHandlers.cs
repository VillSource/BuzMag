using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Queries;

internal static class UomMappings
{
    internal static readonly SortColumnMap<UnitOfMeasure> UomSortMap = new SortColumnMap<UnitOfMeasure>()
        .Add("code", u => u.Code)
        .Add("name", u => u.Name)
        .Add("internationalName", u => u.InternationalName)
        .Add("dimension", u => u.Dimension)
        .Add("sortOrder", u => u.SortOrder)
        .Add("isBaseUnit", u => u.IsBaseUnit)
        .Add("isActive", u => u.IsActive);

    internal static readonly SortColumnMap<UnitOfMeasureConversion> ConversionSortMap = new SortColumnMap<UnitOfMeasureConversion>()
        .Add("fromUomCode", c => c.FromUom!.Code)
        .Add("toUomCode", c => c.ToUom!.Code)
        .Add("factor", c => c.Factor)
        .Add("isActive", c => c.IsActive);

    internal static UnitOfMeasureDto ToDto(UnitOfMeasure u) => new(
        u.Code, u.Name, u.InternationalName, u.Symbol, u.Dimension.Key,
        u.DecimalPlaces, u.RoundingMode.Key, u.IsBaseUnit, u.SortOrder, u.IsSystemSeeded, u.IsActive);
}

public sealed class GetUnitOfMeasureByCodeQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetUnitOfMeasureByCodeQuery, UnitOfMeasureDto>
{
    public async ValueTask<UnitOfMeasureDto> Handle(GetUnitOfMeasureByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var e = await dbContext.UnitsOfMeasure.AsNoTracking().FirstOrDefaultAsync(u => u.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM '{code}' was not found.");
        return UomMappings.ToDto(e);
    }
}

public sealed class SearchUnitsOfMeasureQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchUnitsOfMeasureQuery, PagedResponse<UnitOfMeasureDto>>
{
    public async ValueTask<PagedResponse<UnitOfMeasureDto>> Handle(SearchUnitsOfMeasureQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.UnitsOfMeasure.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Dimension)) { var d = UomDimension.FromKey(query.Dimension); src = src.Where(u => u.Dimension == d); }
        if (query.IsBaseUnit.HasValue) src = src.Where(u => u.IsBaseUnit == query.IsBaseUnit.Value);
        if (query.IsActive.HasValue) src = src.Where(u => u.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(u => EF.Functions.ILike(u.Code, $"%{kw}%") || EF.Functions.ILike(u.Name, $"%{kw}%") || EF.Functions.ILike(u.InternationalName, $"%{kw}%"))
                : src.Where(u => u.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || u.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || u.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = UomMappings.UomSortMap.Apply(src, query.Sort, s => s.OrderBy(u => u.SortOrder).ThenBy(u => u.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);
        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(UomMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchUnitsOfMeasureQueryValidator : AbstractValidator<SearchUnitsOfMeasureQuery>
{
    public SearchUnitsOfMeasureQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.Dimension).Must(UomDimension.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.Dimension));
    }
}

public sealed class GetUomConversionByRefIdQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetUomConversionByRefIdQuery, UomConversionDto>
{
    public async ValueTask<UomConversionDto> Handle(GetUomConversionByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var dto = await dbContext.UomConversions.AsNoTracking()
            .Where(c => c.ReferenceId == query.RefId)
            .Select(c => new UomConversionDto(
                c.ReferenceId,
                c.FromUom != null ? c.FromUom.Code : string.Empty,
                c.ToUom != null ? c.ToUom.Code : string.Empty,
                c.Factor,
                c.AllowInverse,
                c.Description,
                c.IsActive))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM conversion '{query.RefId}' was not found.");
        return dto;
    }
}

public sealed class SearchUomConversionsQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchUomConversionsQuery, PagedResponse<UomConversionDto>>
{
    public async ValueTask<PagedResponse<UomConversionDto>> Handle(SearchUomConversionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.UomConversions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.FromUomCode)) { string f = query.FromUomCode.Trim().ToUpperInvariant(); src = src.Where(c => c.FromUom!.Code == f); }
        if (!string.IsNullOrWhiteSpace(query.ToUomCode)) { string t = query.ToUomCode.Trim().ToUpperInvariant(); src = src.Where(c => c.ToUom!.Code == t); }
        if (query.IsActive.HasValue) src = src.Where(c => c.IsActive == query.IsActive.Value);

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = UomMappings.ConversionSortMap.Apply(
            src,
            query.Sort,
            s => s.OrderBy(c => c.FromUom!.Code).ThenBy(c => c.ToUom!.Code));

        var items = await ordered
            .Skip((page - 1) * size).Take(size)
            .Select(c => new UomConversionDto(
                c.ReferenceId,
                c.FromUom != null ? c.FromUom.Code : string.Empty,
                c.ToUom != null ? c.ToUom.Code : string.Empty,
                c.Factor,
                c.AllowInverse,
                c.Description,
                c.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(items, page, size, total);
    }
}

public sealed class SearchUomConversionsQueryValidator : AbstractValidator<SearchUomConversionsQuery>
{
    public SearchUomConversionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class ConvertUomQuantityQueryHandler(IUomConversionService service) : IQueryHandler<ConvertUomQuantityQuery, UomConversionResultDto>
{
    public ValueTask<UomConversionResultDto> Handle(ConvertUomQuantityQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return service.ConvertAsync(query.Quantity, query.FromUomCode, query.ToUomCode, cancellationToken);
    }
}
