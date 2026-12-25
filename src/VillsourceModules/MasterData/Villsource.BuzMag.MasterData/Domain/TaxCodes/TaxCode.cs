using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.TaxCodes;

public sealed partial class TaxCode : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private TaxCode() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public TaxType TaxType { get; private set; } = TaxType.Vat;
    public decimal Rate { get; private set; }
    public bool IsInclusive { get; private set; }
    public bool IsRecoverable { get; private set; } = true;
    public RoundingMode RoundingMode { get; private set; } = RoundingMode.HalfUp;
    public DateOnly? EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public string? SalesGlAccountCode { get; private set; }
    public string? PurchaseGlAccountCode { get; private set; }
    public bool IsDefault { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static TaxCode Create(
        string code,
        string name,
        string internationalName,
        TaxType taxType,
        decimal rate,
        bool isInclusive = false,
        bool isRecoverable = true,
        RoundingMode? roundingMode = null,
        DateOnly? effectiveFrom = null,
        DateOnly? effectiveTo = null,
        string? salesGlAccountCode = null,
        string? purchaseGlAccountCode = null,
        bool isDefault = false,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 30);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(taxType);
        ValidateTaxRules(taxType, rate, isInclusive, effectiveFrom, effectiveTo);
        if (isDefault && !isActive)
        {
            throw new InvalidOperationException("Cannot create an inactive tax code as default.");
        }

        return new TaxCode
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            TaxType = taxType,
            Rate = rate,
            IsInclusive = isInclusive,
            IsRecoverable = isRecoverable,
            RoundingMode = roundingMode ?? RoundingMode.HalfUp,
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            SalesGlAccountCode = MasterDataCodeRules.NormalizeOptional(salesGlAccountCode),
            PurchaseGlAccountCode = MasterDataCodeRules.NormalizeOptional(purchaseGlAccountCode),
            IsDefault = isDefault,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        TaxType taxType,
        decimal rate,
        bool isInclusive,
        bool isRecoverable,
        RoundingMode roundingMode,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        string? salesGlAccountCode,
        string? purchaseGlAccountCode,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(taxType);
        ArgumentNullException.ThrowIfNull(roundingMode);
        ValidateTaxRules(taxType, rate, isInclusive, effectiveFrom, effectiveTo);

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        TaxType = taxType;
        Rate = rate;
        IsInclusive = isInclusive;
        IsRecoverable = isRecoverable;
        RoundingMode = roundingMode;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        SalesGlAccountCode = MasterDataCodeRules.NormalizeOptional(salesGlAccountCode);
        PurchaseGlAccountCode = MasterDataCodeRules.NormalizeOptional(purchaseGlAccountCode);
        SortOrder = sortOrder;
    }

    public void SetDefault(bool isDefault)
    {
        EnsureNotDeleted();
        if (isDefault && !IsActive)
        {
            throw new InvalidOperationException("Cannot set an inactive tax code as default.");
        }

        IsDefault = isDefault;
    }

    public void Activate()
    {
        EnsureNotDeleted();
        IsActive = true;
    }

    public void Deactivate()
    {
        EnsureNotDeleted();
        if (IsDefault)
        {
            throw new InvalidOperationException("Cannot deactivate the default tax code.");
        }

        IsActive = false;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        if (IsSystemSeeded)
        {
            throw new InvalidOperationException($"System-seeded tax code '{Code}' cannot be deleted. Deactivate it instead.");
        }

        if (IsDefault)
        {
            throw new InvalidOperationException("Cannot delete the default tax code.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public (decimal NetAmount, decimal TaxAmount, decimal GrossAmount) Calculate(
        decimal amount,
        bool? overrideIsInclusive = null,
        int decimals = 2)
    {
        bool inclusive = overrideIsInclusive ?? IsInclusive;
        decimal factor = Rate / 100m;

        if (TaxType == TaxType.Exempt || factor == 0m)
        {
            decimal rounded = RoundingMode.Round(amount, decimals);
            return (rounded, 0m, rounded);
        }

        if (TaxType == TaxType.Withholding)
        {
            decimal baseAmt = RoundingMode.Round(amount, decimals);
            decimal wht = RoundingMode.Round(baseAmt * factor, decimals);
            return (baseAmt, wht, baseAmt - wht);
        }

        if (inclusive)
        {
            decimal gross = RoundingMode.Round(amount, decimals);
            decimal net = RoundingMode.Round(gross / (1m + factor), decimals);
            decimal tax = gross - net;
            return (net, tax, gross);
        }
        else
        {
            decimal net = RoundingMode.Round(amount, decimals);
            decimal tax = RoundingMode.Round(net * factor, decimals);
            return (net, tax, net + tax);
        }
    }

    private static void ValidateTaxRules(TaxType taxType, decimal rate, bool isInclusive, DateOnly? effectiveFrom, DateOnly? effectiveTo)
    {
        if (rate is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(rate), "Tax rate must be between 0 and 100.");
        }

        if (isInclusive && !taxType.AllowsInclusive)
        {
            throw new InvalidOperationException($"Tax type '{taxType.Key}' does not allow tax-inclusive pricing.");
        }

        if (effectiveFrom.HasValue && effectiveTo.HasValue && effectiveTo.Value < effectiveFrom.Value)
        {
            throw new InvalidOperationException("EffectiveTo must be greater than or equal to EffectiveFrom.");
        }
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"TaxCode '{ReferenceId}' has already been deleted.");
        }
    }
}
