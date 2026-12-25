namespace Villsource.BuzMag.MasterData.Contracts.Dtos.UnitsOfMeasure;

public sealed record UnitOfMeasureDto(
    string Code,
    string Name,
    string InternationalName,
    string Symbol,
    string Dimension,
    int DecimalPlaces,
    string RoundingMode,
    bool IsBaseUnit,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);

public sealed record UomConversionDto(
    string RefId,
    string FromUomCode,
    string ToUomCode,
    decimal Factor,
    bool AllowInverse,
    string? Description,
    bool IsActive);

public sealed record UomConversionResultDto(
    string FromUomCode,
    string ToUomCode,
    decimal SourceQuantity,
    decimal ConvertedQuantity,
    decimal EffectiveFactor,
    string ConversionPath);
