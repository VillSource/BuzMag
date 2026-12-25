using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TaxCodes;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.TaxCodes;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.TaxCodes;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.TaxCodes.Queries;

internal static class TaxCodeMappings
{
    internal static readonly SortColumnMap<TaxCode> SortMap = new SortColumnMap<TaxCode>()
        .Add("code", t => t.Code)
        .Add("name", t => t.Name)
        .Add("internationalName", t => t.InternationalName)
        .Add("taxType", t => t.TaxType)
        .Add("rate", t => t.Rate)
        .Add("sortOrder", t => t.SortOrder)
        .Add("isDefault", t => t.IsDefault)
        .Add("isActive", t => t.IsActive);

    internal static TaxCodeDto ToDto(TaxCode t) => new(
        t.Code, t.Name, t.InternationalName, t.TaxType.Key, t.Rate,
        t.IsInclusive, t.IsRecoverable, t.RoundingMode.Key, t.EffectiveFrom, t.EffectiveTo,
        t.SalesGlAccountCode, t.PurchaseGlAccountCode, t.IsDefault, t.SortOrder, t.IsSystemSeeded, t.IsActive);
}

public sealed class GetTaxCodeByCodeQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetTaxCodeByCodeQuery, TaxCodeDto>
{
    public async ValueTask<TaxCodeDto> Handle(GetTaxCodeByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var e = await dbContext.TaxCodes.AsNoTracking().FirstOrDefaultAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{code}' was not found.");
        return TaxCodeMappings.ToDto(e);
    }
}

public sealed class CalculateTaxQueryHandler(ITaxCalculationService service) : IQueryHandler<CalculateTaxQuery, TaxCalculationResultDto>
{
    public ValueTask<TaxCalculationResultDto> Handle(CalculateTaxQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return service.CalculateAsync(query.TaxCode, query.Amount, query.OverrideIsInclusive, cancellationToken);
    }
}

public sealed class CalculateTaxQueryValidator : AbstractValidator<CalculateTaxQuery>
{
    public CalculateTaxQueryValidator() => RuleFor(x => x.TaxCode).NotEmpty().MaximumLength(30);
}

public sealed class SearchTaxCodesQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchTaxCodesQuery, PagedResponse<TaxCodeDto>>
{
    public async ValueTask<PagedResponse<TaxCodeDto>> Handle(SearchTaxCodesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.TaxCodes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.TaxType)) { var tt = TaxType.FromKey(query.TaxType); src = src.Where(t => t.TaxType == tt); }
        if (query.IsInclusive.HasValue) src = src.Where(t => t.IsInclusive == query.IsInclusive.Value);
        if (query.IsActive.HasValue) src = src.Where(t => t.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(t => EF.Functions.ILike(t.Code, $"%{kw}%") || EF.Functions.ILike(t.Name, $"%{kw}%") || EF.Functions.ILike(t.InternationalName, $"%{kw}%"))
                : src.Where(t => t.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || t.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || t.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = TaxCodeMappings.SortMap.Apply(src, query.Sort, s => s.OrderBy(t => t.SortOrder).ThenBy(t => t.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);
        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(TaxCodeMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchTaxCodesQueryValidator : AbstractValidator<SearchTaxCodesQuery>
{
    public SearchTaxCodesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.TaxType).Must(TaxType.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.TaxType));
    }
}
