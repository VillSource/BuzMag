using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.UnitsOfMeasure;

namespace Villsource.BuzMag.MasterData.Contracts.v1.UnitsOfMeasure;

public sealed record CreateUnitOfMeasureCommand(
    string Code,
    string Name,
    string InternationalName,
    string Symbol,
    string Dimension,
    int DecimalPlaces = 2,
    string RoundingMode = "HALF_UP",
    bool IsBaseUnit = false,
    int SortOrder = 0,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdateUnitOfMeasureCommand(
    string Code,
    string Name,
    string InternationalName,
    string Symbol,
    string Dimension,
    int DecimalPlaces = 2,
    string RoundingMode = "HALF_UP",
    bool IsBaseUnit = false,
    int SortOrder = 0) : ICommand<string>;

public sealed record ActivateUnitOfMeasureCommand(string Code) : ICommand<string>;
public sealed record DeactivateUnitOfMeasureCommand(string Code) : ICommand<string>;
public sealed record DeleteUnitOfMeasureCommand(string Code) : ICommand<string>;

public sealed record GetUnitOfMeasureByCodeQuery(string Code) : IQuery<UnitOfMeasureDto>;

public sealed record SearchUnitsOfMeasureQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Dimension = null,
    bool? IsBaseUnit = null,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<UnitOfMeasureDto>>;

public sealed record CreateUomConversionCommand(
    string FromUomCode,
    string ToUomCode,
    decimal Factor,
    bool AllowInverse = true,
    string? Description = null,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdateUomConversionCommand(
    string RefId,
    decimal Factor,
    bool AllowInverse = true,
    string? Description = null) : ICommand<string>;

public sealed record ActivateUomConversionCommand(string RefId) : ICommand<string>;
public sealed record DeactivateUomConversionCommand(string RefId) : ICommand<string>;
public sealed record DeleteUomConversionCommand(string RefId) : ICommand<string>;

public sealed record GetUomConversionByRefIdQuery(string RefId) : IQuery<UomConversionDto>;

public sealed record SearchUomConversionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? FromUomCode = null,
    string? ToUomCode = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<UomConversionDto>>;

public sealed record ConvertUomQuantityQuery(
    decimal Quantity,
    string FromUomCode,
    string ToUomCode) : IQuery<UomConversionResultDto>;
