using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.ExchangeRates;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.ExchangeRates;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.ExchangeRates;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.ExchangeRates.Queries;

internal static class ExchangeRateMappings
{
    internal static readonly SortColumnMap<ExchangeRate> SortMap = new SortColumnMap<ExchangeRate>()
        .Add("effectiveDate", x => x.EffectiveDate)
        .Add("rate", x => x.Rate)
        .Add("baseCurrencyCode", x => x.BaseCurrency!.Code)
        .Add("targetCurrencyCode", x => x.TargetCurrency!.Code)
        .Add("rateType", x => x.RateType)
        .Add("isActive", x => x.IsActive);
}

public sealed class GetExchangeRateByRefIdQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<GetExchangeRateByRefIdQuery, ExchangeRateDto>
{
    public async ValueTask<ExchangeRateDto> Handle(GetExchangeRateByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var dto = await dbContext.ExchangeRates.AsNoTracking()
            .Where(x => x.ReferenceId == query.RefId)
            .Select(r => new ExchangeRateDto(
                r.ReferenceId,
                r.BaseCurrency!.Code,
                r.TargetCurrency!.Code,
                r.RateType.Key,
                r.Rate,
                r.UnitMultiplier,
                r.EffectiveDate,
                r.ExpiryDate,
                r.Source,
                r.IsActive))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"ExchangeRate '{query.RefId}' was not found.");
        return dto;
    }
}

public sealed class GetEffectiveExchangeRateQueryHandler(ICurrencyExchangeService service)
    : IQueryHandler<GetEffectiveExchangeRateQuery, ExchangeRateDto>
{
    public ValueTask<ExchangeRateDto> Handle(GetEffectiveExchangeRateQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return service.GetEffectiveRateAsync(query.BaseCurrencyCode, query.TargetCurrencyCode, query.AsOfDate, query.RateType, cancellationToken);
    }
}

public sealed class ConvertCurrencyQueryHandler(ICurrencyExchangeService service)
    : IQueryHandler<ConvertCurrencyQuery, CurrencyConversionResultDto>
{
    public ValueTask<CurrencyConversionResultDto> Handle(ConvertCurrencyQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return service.ConvertAsync(query.Amount, query.FromCurrencyCode, query.ToCurrencyCode, query.AsOfDate, query.RateType, cancellationToken);
    }
}

public sealed class SearchExchangeRatesQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<SearchExchangeRatesQuery, PagedResponse<ExchangeRateDto>>
{
    public async ValueTask<PagedResponse<ExchangeRateDto>> Handle(SearchExchangeRatesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);

        var q = dbContext.ExchangeRates.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.BaseCurrencyCode))
        {
            string b = query.BaseCurrencyCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.BaseCurrency!.Code == b);
        }

        if (!string.IsNullOrWhiteSpace(query.TargetCurrencyCode))
        {
            string t = query.TargetCurrencyCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TargetCurrency!.Code == t);
        }

        if (!string.IsNullOrWhiteSpace(query.RateType))
        {
            var rt = ExchangeRateType.FromKey(query.RateType);
            q = q.Where(x => x.RateType == rt);
        }

        if (query.FromDate.HasValue) q = q.Where(x => x.EffectiveDate >= query.FromDate.Value);
        if (query.ToDate.HasValue) q = q.Where(x => x.EffectiveDate <= query.ToDate.Value);
        if (query.IsActive.HasValue) q = q.Where(x => x.IsActive == query.IsActive.Value);

        long total = await q.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = ExchangeRateMappings.SortMap.Apply(
            q,
            query.Sort,
            s => s.OrderByDescending(x => x.EffectiveDate).ThenBy(x => x.BaseCurrency!.Code).ThenBy(x => x.TargetCurrency!.Code));

        var items = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new ExchangeRateDto(
                r.ReferenceId,
                r.BaseCurrency!.Code,
                r.TargetCurrency!.Code,
                r.RateType.Key,
                r.Rate,
                r.UnitMultiplier,
                r.EffectiveDate,
                r.ExpiryDate,
                r.Source,
                r.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(items, page, size, total);
    }
}

public sealed class SearchExchangeRatesQueryValidator : AbstractValidator<SearchExchangeRatesQuery>
{
    public SearchExchangeRatesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.RateType).Must(ExchangeRateType.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.RateType));
    }
}
