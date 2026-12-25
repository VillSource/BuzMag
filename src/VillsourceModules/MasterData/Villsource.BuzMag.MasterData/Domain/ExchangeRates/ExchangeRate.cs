using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.BuzMag.MasterData.Domain.Currencies;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.ExchangeRates;

public sealed partial class ExchangeRate : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private ExchangeRate() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid BaseCurrencyId { get; private set; }
    public Currency? BaseCurrency { get; }
    public Guid TargetCurrencyId { get; private set; }
    public Currency? TargetCurrency { get; }
    public ExchangeRateType RateType { get; private set; } = ExchangeRateType.Spot;
    public decimal Rate { get; private set; }
    public int UnitMultiplier { get; private set; } = 1;
    public DateOnly EffectiveDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string? Source { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static ExchangeRate Create(
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        ExchangeRateType rateType,
        decimal rate,
        DateOnly effectiveDate,
        int unitMultiplier = 1,
        DateOnly? expiryDate = null,
        string? source = null,
        bool isActive = true)
    {
        if (baseCurrencyId == Guid.Empty) throw new ArgumentException("BaseCurrencyId cannot be empty.", nameof(baseCurrencyId));
        if (targetCurrencyId == Guid.Empty) throw new ArgumentException("TargetCurrencyId cannot be empty.", nameof(targetCurrencyId));
        if (baseCurrencyId == targetCurrencyId)
        {
            throw new InvalidOperationException("Base currency and target currency must be different.");
        }

        ArgumentNullException.ThrowIfNull(rateType);
        ValidateRate(rate, unitMultiplier, effectiveDate, expiryDate);

        return new ExchangeRate
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            BaseCurrencyId = baseCurrencyId,
            TargetCurrencyId = targetCurrencyId,
            RateType = rateType,
            Rate = rate,
            UnitMultiplier = unitMultiplier,
            EffectiveDate = effectiveDate,
            ExpiryDate = expiryDate,
            Source = MasterDataCodeRules.NormalizeOptional(source),
            IsActive = isActive
        };
    }

    public void Update(decimal rate, int unitMultiplier, DateOnly? expiryDate, string? source)
    {
        EnsureNotDeleted();
        ValidateRate(rate, unitMultiplier, EffectiveDate, expiryDate);

        Rate = rate;
        UnitMultiplier = unitMultiplier;
        ExpiryDate = expiryDate;
        Source = MasterDataCodeRules.NormalizeOptional(source);
    }

    public decimal EffectiveUnitRate => UnitMultiplier == 1 ? Rate : Rate / UnitMultiplier;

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

    private static void ValidateRate(decimal rate, int unitMultiplier, DateOnly effectiveDate, DateOnly? expiryDate)
    {
        if (rate <= 0m) throw new ArgumentOutOfRangeException(nameof(rate), "Exchange rate must be greater than zero.");
        if (unitMultiplier <= 0) throw new ArgumentOutOfRangeException(nameof(unitMultiplier), "UnitMultiplier must be greater than zero.");
        if (expiryDate.HasValue && expiryDate.Value < effectiveDate)
        {
            throw new InvalidOperationException("ExpiryDate must be greater than or equal to EffectiveDate.");
        }
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"ExchangeRate '{ReferenceId}' has already been deleted.");
        }
    }
}
