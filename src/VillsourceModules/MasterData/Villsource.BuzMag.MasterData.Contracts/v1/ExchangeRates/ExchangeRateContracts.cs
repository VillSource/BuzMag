using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.ExchangeRates;

namespace Villsource.BuzMag.MasterData.Contracts.v1.ExchangeRates;

public sealed record UpsertExchangeRateItem(
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    string RateType,
    decimal Rate,
    DateOnly EffectiveDate,
    int UnitMultiplier = 1,
    DateOnly? ExpiryDate = null,
    string? Source = null);

public sealed record CreateExchangeRateCommand(
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    string RateType,
    decimal Rate,
    DateOnly EffectiveDate,
    int UnitMultiplier = 1,
    DateOnly? ExpiryDate = null,
    string? Source = null,
    bool IsActive = true) : ICommand<string>;

public sealed record BulkUpsertExchangeRatesCommand(
    IReadOnlyList<UpsertExchangeRateItem> Rates) : ICommand<int>;

public sealed record UpdateExchangeRateCommand(
    string RefId,
    decimal Rate,
    int UnitMultiplier = 1,
    DateOnly? ExpiryDate = null,
    string? Source = null) : ICommand<string>;

public sealed record ActivateExchangeRateCommand(string RefId) : ICommand<string>;
public sealed record DeactivateExchangeRateCommand(string RefId) : ICommand<string>;
public sealed record DeleteExchangeRateCommand(string RefId) : ICommand<string>;

public sealed record GetExchangeRateByRefIdQuery(string RefId) : IQuery<ExchangeRateDto>;

public sealed record GetEffectiveExchangeRateQuery(
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    DateOnly AsOfDate,
    string? RateType = null) : IQuery<ExchangeRateDto>;

public sealed record ConvertCurrencyQuery(
    decimal Amount,
    string FromCurrencyCode,
    string ToCurrencyCode,
    DateOnly AsOfDate,
    string? RateType = null) : IQuery<CurrencyConversionResultDto>;

public sealed record SearchExchangeRatesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? BaseCurrencyCode = null,
    string? TargetCurrencyCode = null,
    string? RateType = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<ExchangeRateDto>>;
