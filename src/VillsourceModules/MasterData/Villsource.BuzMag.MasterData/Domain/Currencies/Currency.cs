using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.Currencies;

public sealed partial class Currency : BaseEntity<Guid>, IGlobalEntity, IAuditableEntity, ISoftDeletable
{
    private Currency() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string? NumericCode { get; private set; }
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public string Symbol { get; private set; } = null!;
    public bool SymbolBeforeAmount { get; private set; } = true;
    public int DecimalPlaces { get; private set; } = 2;
    public RoundingMode RoundingMode { get; private set; } = RoundingMode.HalfUp;
    public decimal CashRoundingIncrement { get; private set; } = 0.01m;
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Currency Create(
        string code,
        string name,
        string internationalName,
        string symbol,
        string? numericCode = null,
        bool symbolBeforeAmount = true,
        int decimalPlaces = 2,
        RoundingMode? roundingMode = null,
        decimal cashRoundingIncrement = 0.01m,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 10);
        if (normalizedCode.Length < 3)
        {
            throw new ArgumentException("Currency code must be at least 3 characters (ISO 4217).", nameof(code));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        ValidateNumericOptions(decimalPlaces, cashRoundingIncrement);

        return new Currency
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            NumericCode = MasterDataCodeRules.NormalizeOptional(numericCode),
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            Symbol = symbol.Trim(),
            SymbolBeforeAmount = symbolBeforeAmount,
            DecimalPlaces = decimalPlaces,
            RoundingMode = roundingMode ?? RoundingMode.HalfUp,
            CashRoundingIncrement = cashRoundingIncrement,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        string symbol,
        string? numericCode,
        bool symbolBeforeAmount,
        int decimalPlaces,
        RoundingMode roundingMode,
        decimal cashRoundingIncrement,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        ArgumentNullException.ThrowIfNull(roundingMode);
        ValidateNumericOptions(decimalPlaces, cashRoundingIncrement);

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        Symbol = symbol.Trim();
        NumericCode = MasterDataCodeRules.NormalizeOptional(numericCode);
        SymbolBeforeAmount = symbolBeforeAmount;
        DecimalPlaces = decimalPlaces;
        RoundingMode = roundingMode;
        CashRoundingIncrement = cashRoundingIncrement;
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
            throw new InvalidOperationException($"System-seeded currency '{Code}' cannot be deleted. Deactivate it instead.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public decimal RoundAmount(decimal amount) => RoundingMode.Round(amount, DecimalPlaces);

    public decimal RoundCash(decimal amount)
    {
        if (CashRoundingIncrement <= 0m) return RoundAmount(amount);
        var scaled = RoundingMode.Round(amount / CashRoundingIncrement, 0);
        return RoundAmount(scaled * CashRoundingIncrement);
    }

    private static void ValidateNumericOptions(int decimalPlaces, decimal cashRoundingIncrement)
    {
        if (decimalPlaces is < 0 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "DecimalPlaces must be between 0 and 6.");
        }

        if (cashRoundingIncrement <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(cashRoundingIncrement), "CashRoundingIncrement must be greater than zero.");
        }
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Currency '{Code}' has already been deleted.");
        }
    }
}
