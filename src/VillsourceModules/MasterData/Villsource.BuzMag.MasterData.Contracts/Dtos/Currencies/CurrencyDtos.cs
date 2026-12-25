namespace Villsource.BuzMag.MasterData.Contracts.Dtos.Currencies;

public sealed record CurrencyDto(
    string Code,
    string? NumericCode,
    string Name,
    string InternationalName,
    string Symbol,
    bool SymbolBeforeAmount,
    int DecimalPlaces,
    string RoundingMode,
    decimal CashRoundingIncrement,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);
