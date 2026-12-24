using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TaxCodes;

namespace Villsource.BuzMag.MasterData.Contracts.v1.TaxCodes;

public sealed record CreateTaxCodeCommand(
    string Code,
    string Name,
    string InternationalName,
    string TaxType,
    decimal Rate,
    bool IsInclusive = false,
    bool IsRecoverable = true,
    string RoundingMode = "HALF_UP",
    DateOnly? EffectiveFrom = null,
    DateOnly? EffectiveTo = null,
    string? SalesGlAccountCode = null,
    string? PurchaseGlAccountCode = null,
    bool IsDefault = false,
    int SortOrder = 0,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdateTaxCodeCommand(
    string Code,
    string Name,
    string InternationalName,
    string TaxType,
    decimal Rate,
    bool IsInclusive = false,
    bool IsRecoverable = true,
    string RoundingMode = "HALF_UP",
    DateOnly? EffectiveFrom = null,
    DateOnly? EffectiveTo = null,
    string? SalesGlAccountCode = null,
    string? PurchaseGlAccountCode = null,
    int SortOrder = 0) : ICommand<string>;

public sealed record SetDefaultTaxCodeCommand(string Code) : ICommand<string>;
public sealed record ActivateTaxCodeCommand(string Code) : ICommand<string>;
public sealed record DeactivateTaxCodeCommand(string Code) : ICommand<string>;
public sealed record DeleteTaxCodeCommand(string Code) : ICommand<string>;

public sealed record GetTaxCodeByCodeQuery(string Code) : IQuery<TaxCodeDto>;

public sealed record CalculateTaxQuery(
    string TaxCode,
    decimal Amount,
    bool? OverrideIsInclusive = null) : IQuery<TaxCalculationResultDto>;

public sealed record SearchTaxCodesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? TaxType = null,
    bool? IsInclusive = null,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<TaxCodeDto>>;
