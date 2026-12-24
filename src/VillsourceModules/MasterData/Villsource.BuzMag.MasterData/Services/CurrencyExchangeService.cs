using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.ExchangeRates;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Data;

namespace Villsource.BuzMag.MasterData.Services;

public sealed class CurrencyExchangeService(MasterDataDbContext dbContext) : ICurrencyExchangeService
{
    public async ValueTask<ExchangeRateDto> GetEffectiveRateAsync(
        string baseCurrencyCode,
        string targetCurrencyCode,
        DateOnly asOfDate,
        string? rateType = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseCurrencyCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetCurrencyCode);

        string from = baseCurrencyCode.Trim().ToUpperInvariant();
        string to = targetCurrencyCode.Trim().ToUpperInvariant();
        var type = string.IsNullOrWhiteSpace(rateType) ? ExchangeRateType.Spot : ExchangeRateType.FromKey(rateType);

        var rate = await dbContext.ExchangeRates
            .AsNoTracking()
            .Where(x => x.IsActive
                && x.BaseCurrency!.IsActive
                && x.TargetCurrency!.IsActive
                && x.BaseCurrency.Code == from
                && x.TargetCurrency.Code == to
                && x.RateType == type
                && x.EffectiveDate <= asOfDate
                && (!x.ExpiryDate.HasValue || x.ExpiryDate.Value >= asOfDate))
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => new ExchangeRateDto(
                x.ReferenceId,
                x.BaseCurrency!.Code,
                x.TargetCurrency!.Code,
                x.RateType.Key,
                x.Rate,
                x.UnitMultiplier,
                x.EffectiveDate,
                x.ExpiryDate,
                x.Source,
                x.IsActive))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"No active '{type.Key}' exchange rate found for {from} -> {to} as of {asOfDate:yyyy-MM-dd}.");

        return rate;
    }

    public async ValueTask<CurrencyConversionResultDto> ConvertAsync(
        decimal amount,
        string fromCurrencyCode,
        string toCurrencyCode,
        DateOnly asOfDate,
        string? rateType = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fromCurrencyCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(toCurrencyCode);

        string from = fromCurrencyCode.Trim().ToUpperInvariant();
        string to = toCurrencyCode.Trim().ToUpperInvariant();
        var type = string.IsNullOrWhiteSpace(rateType) ? ExchangeRateType.Spot : ExchangeRateType.FromKey(rateType);

        var currencies = await dbContext.Currencies
            .AsNoTracking()
            .Where(c => c.Code == from || c.Code == to)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var sourceCurrency = currencies.FirstOrDefault(c => c.Code == from)
            ?? throw new NotFoundException($"Source currency '{from}' was not found.");
        var targetCurrency = currencies.FirstOrDefault(c => c.Code == to)
            ?? throw new NotFoundException($"Target currency '{to}' was not found.");

        if (!sourceCurrency.IsActive)
        {
            throw new InvalidOperationException($"Source currency '{from}' is inactive.");
        }

        if (!targetCurrency.IsActive)
        {
            throw new InvalidOperationException($"Target currency '{to}' is inactive.");
        }

        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
        {
            return new CurrencyConversionResultDto(from, to, amount, targetCurrency.RoundAmount(amount), 1m, false, type.Key, asOfDate);
        }

        // Single query for direct and inverse effective rates.
        // Note: Base-currency triangulation moves to LegalEntity.BaseCurrencyCode in the next phase.
        var pairRates = await dbContext.ExchangeRates
            .AsNoTracking()
            .Where(x => x.IsActive
                && x.RateType == type
                && x.EffectiveDate <= asOfDate
                && (!x.ExpiryDate.HasValue || x.ExpiryDate.Value >= asOfDate)
                && ((x.BaseCurrencyId == sourceCurrency.Id && x.TargetCurrencyId == targetCurrency.Id)
                    || (x.BaseCurrencyId == targetCurrency.Id && x.TargetCurrencyId == sourceCurrency.Id)))
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => new RateCandidate(x.BaseCurrencyId, x.TargetCurrencyId, x.Rate, x.UnitMultiplier, x.RateType.Key, x.EffectiveDate))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var direct = pairRates.FirstOrDefault(x => x.BaseCurrencyId == sourceCurrency.Id && x.TargetCurrencyId == targetCurrency.Id);
        if (direct is not null)
        {
            decimal unitRate = direct.EffectiveUnitRate;
            decimal converted = targetCurrency.RoundAmount(amount * unitRate);
            return new CurrencyConversionResultDto(from, to, amount, converted, unitRate, false, direct.RateType, direct.EffectiveDate);
        }

        var inverse = pairRates.FirstOrDefault(x => x.BaseCurrencyId == targetCurrency.Id && x.TargetCurrencyId == sourceCurrency.Id);
        if (inverse is not null)
        {
            decimal inverseRate = 1m / inverse.EffectiveUnitRate;
            decimal convertedInverse = targetCurrency.RoundAmount(amount * inverseRate);
            return new CurrencyConversionResultDto(from, to, amount, convertedInverse, inverseRate, true, inverse.RateType, inverse.EffectiveDate);
        }

        throw new NotFoundException($"No active '{type.Key}' exchange rate (direct or inverse) found for {from} -> {to} as of {asOfDate:yyyy-MM-dd}.");
    }

    private sealed record RateCandidate(
        Guid BaseCurrencyId,
        Guid TargetCurrencyId,
        decimal Rate,
        int UnitMultiplier,
        string RateType,
        DateOnly EffectiveDate)
    {
        public decimal EffectiveUnitRate => Rate / UnitMultiplier;
    }
}
