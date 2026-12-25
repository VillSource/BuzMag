namespace Villsource.BuzMag.MasterData.Contracts.Dtos.TaxCodes;

public sealed record TaxCodeDto(
    string Code,
    string Name,
    string InternationalName,
    string TaxType,
    decimal Rate,
    bool IsInclusive,
    bool IsRecoverable,
    string RoundingMode,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    string? SalesGlAccountCode,
    string? PurchaseGlAccountCode,
    bool IsDefault,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);

public sealed record TaxCalculationResultDto(
    string TaxCode,
    string TaxType,
    decimal Rate,
    bool IsInclusive,
    decimal InputAmount,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount);
