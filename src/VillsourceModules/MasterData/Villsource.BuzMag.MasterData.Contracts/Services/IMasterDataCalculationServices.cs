using Villsource.BuzMag.MasterData.Contracts.Dtos.ExchangeRates;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentTerms;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TaxCodes;
using Villsource.BuzMag.MasterData.Contracts.Dtos.UnitsOfMeasure;

namespace Villsource.BuzMag.MasterData.Contracts.Services;

public interface ICurrencyExchangeService
{
    ValueTask<ExchangeRateDto> GetEffectiveRateAsync(
        string baseCurrencyCode,
        string targetCurrencyCode,
        DateOnly asOfDate,
        string? rateType = null,
        CancellationToken cancellationToken = default);

    ValueTask<CurrencyConversionResultDto> ConvertAsync(
        decimal amount,
        string fromCurrencyCode,
        string toCurrencyCode,
        DateOnly asOfDate,
        string? rateType = null,
        CancellationToken cancellationToken = default);
}

public interface IUomConversionService
{
    ValueTask<UomConversionResultDto> ConvertAsync(
        decimal quantity,
        string fromUomCode,
        string toUomCode,
        CancellationToken cancellationToken = default);
}

public interface ITaxCalculationService
{
    ValueTask<TaxCalculationResultDto> CalculateAsync(
        string taxCode,
        decimal amount,
        bool? overrideIsInclusive = null,
        CancellationToken cancellationToken = default);
}

public interface IPaymentTermCalculator
{
    ValueTask<PaymentTermScheduleDto> CalculateScheduleAsync(
        string paymentTermCode,
        DateOnly documentDate,
        decimal? amount = null,
        CancellationToken cancellationToken = default);
}
