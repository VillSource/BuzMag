using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;

public sealed partial class UnitOfMeasure : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private UnitOfMeasure() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public string Symbol { get; private set; } = null!;
    public UomDimension Dimension { get; private set; } = UomDimension.Count;
    public int DecimalPlaces { get; private set; } = 2;
    public RoundingMode RoundingMode { get; private set; } = RoundingMode.HalfUp;
    public bool IsBaseUnit { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static UnitOfMeasure Create(
        string code,
        string name,
        string internationalName,
        string symbol,
        UomDimension dimension,
        int decimalPlaces = 2,
        RoundingMode? roundingMode = null,
        bool isBaseUnit = false,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 20);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        ArgumentNullException.ThrowIfNull(dimension);
        if (decimalPlaces is < 0 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "DecimalPlaces must be between 0 and 6.");
        }

        return new UnitOfMeasure
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            Symbol = symbol.Trim(),
            Dimension = dimension,
            DecimalPlaces = decimalPlaces,
            RoundingMode = roundingMode ?? RoundingMode.HalfUp,
            IsBaseUnit = isBaseUnit,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        string symbol,
        UomDimension dimension,
        int decimalPlaces,
        RoundingMode roundingMode,
        bool isBaseUnit,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        ArgumentNullException.ThrowIfNull(dimension);
        ArgumentNullException.ThrowIfNull(roundingMode);
        if (decimalPlaces is < 0 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "DecimalPlaces must be between 0 and 6.");
        }

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        Symbol = symbol.Trim();
        Dimension = dimension;
        DecimalPlaces = decimalPlaces;
        RoundingMode = roundingMode;
        IsBaseUnit = isBaseUnit;
        SortOrder = sortOrder;
    }

    public void Activate()
    {
        EnsureNotDeleted();
        IsActive = true;
    }

    public void Deactivate()
    {
        EnsureNotDeleted();
        IsActive = false;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        if (IsSystemSeeded)
        {
            throw new InvalidOperationException($"System-seeded UoM '{Code}' cannot be deleted. Deactivate it instead.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public decimal RoundQuantity(decimal qty) => RoundingMode.Round(qty, DecimalPlaces);

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"UnitOfMeasure '{ReferenceId}' has already been deleted.");
        }
    }
}
