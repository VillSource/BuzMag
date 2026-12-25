using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;

public sealed partial class UnitOfMeasureConversion : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private UnitOfMeasureConversion() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid FromUomId { get; private set; }
    public UnitOfMeasure? FromUom { get; }
    public Guid ToUomId { get; private set; }
    public UnitOfMeasure? ToUom { get; }
    public decimal Factor { get; private set; }
    public bool AllowInverse { get; private set; } = true;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static UnitOfMeasureConversion Create(
        Guid fromUomId,
        Guid toUomId,
        decimal factor,
        bool allowInverse = true,
        string? description = null,
        bool isActive = true)
    {
        if (fromUomId == Guid.Empty) throw new ArgumentException("FromUomId cannot be empty.", nameof(fromUomId));
        if (toUomId == Guid.Empty) throw new ArgumentException("ToUomId cannot be empty.", nameof(toUomId));
        if (fromUomId == toUomId) throw new InvalidOperationException("FromUom and ToUom must be different.");
        if (factor <= 0m) throw new ArgumentOutOfRangeException(nameof(factor), "Conversion factor must be greater than zero.");

        return new UnitOfMeasureConversion
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            FromUomId = fromUomId,
            ToUomId = toUomId,
            Factor = factor,
            AllowInverse = allowInverse,
            Description = MasterDataCodeRules.NormalizeOptional(description),
            IsActive = isActive
        };
    }

    public void Update(decimal factor, bool allowInverse, string? description)
    {
        EnsureNotDeleted();
        if (factor <= 0m) throw new ArgumentOutOfRangeException(nameof(factor), "Conversion factor must be greater than zero.");

        Factor = factor;
        AllowInverse = allowInverse;
        Description = MasterDataCodeRules.NormalizeOptional(description);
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
        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"UnitOfMeasureConversion '{ReferenceId}' has already been deleted.");
        }
    }
}
