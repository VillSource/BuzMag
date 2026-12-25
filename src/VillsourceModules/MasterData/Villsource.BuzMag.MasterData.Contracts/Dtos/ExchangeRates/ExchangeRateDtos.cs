namespace Villsource.BuzMag.MasterData.Contracts.Dtos.ExchangeRates;

public sealed record ExchangeRateDto(
    string RefId,
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    string RateType,
    decimal Rate,
    int UnitMultiplier,
    DateOnly EffectiveDate,
    DateOnly? ExpiryDate,
    string? Source,
    bool IsActive);

public sealed record CurrencyConversionResultDto(
    string FromCurrencyCode,
    string ToCurrencyCode,
    decimal SourceAmount,
    decimal ConvertedAmount,
    decimal EffectiveRate,
    bool UsedInverseRate,
    string RateType,
    DateOnly EffectiveDate);
