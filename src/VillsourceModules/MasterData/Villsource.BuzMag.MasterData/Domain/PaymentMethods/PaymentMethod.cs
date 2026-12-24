using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.PaymentMethods;

public sealed partial class PaymentMethod : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private PaymentMethod() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public PaymentMethodCategory Category { get; private set; } = PaymentMethodCategory.BankTransfer;
    public bool RequiresBankAccount { get; private set; }
    public bool RequiresReferenceNumber { get; private set; }
    public bool RequiresChequeDate { get; private set; }
    public decimal SurchargePercent { get; private set; }
    public bool IsDefault { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static PaymentMethod Create(
        string code,
        string name,
        string internationalName,
        PaymentMethodCategory category,
        bool requiresBankAccount = false,
        bool requiresReferenceNumber = false,
        bool requiresChequeDate = false,
        decimal surchargePercent = 0m,
        bool isDefault = false,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 30);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(category);
        if (surchargePercent is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(surchargePercent), "SurchargePercent must be between 0 and 100.");
        }

        if (isDefault && !isActive)
        {
            throw new InvalidOperationException("Cannot create an inactive payment method as default.");
        }

        return new PaymentMethod
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            Category = category,
            RequiresBankAccount = requiresBankAccount,
            RequiresReferenceNumber = requiresReferenceNumber,
            RequiresChequeDate = requiresChequeDate,
            SurchargePercent = surchargePercent,
            IsDefault = isDefault,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        PaymentMethodCategory category,
        bool requiresBankAccount,
        bool requiresReferenceNumber,
        bool requiresChequeDate,
        decimal surchargePercent,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(category);
        if (surchargePercent is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(surchargePercent), "SurchargePercent must be between 0 and 100.");
        }

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        Category = category;
        RequiresBankAccount = requiresBankAccount;
        RequiresReferenceNumber = requiresReferenceNumber;
        RequiresChequeDate = requiresChequeDate;
        SurchargePercent = surchargePercent;
        SortOrder = sortOrder;
    }

    public void SetDefault(bool isDefault)
    {
        EnsureNotDeleted();
        if (isDefault && !IsActive)
        {
            throw new InvalidOperationException("Cannot set an inactive payment method as default.");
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
            throw new InvalidOperationException("Cannot deactivate the default payment method.");
        }

        IsActive = false;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        if (IsSystemSeeded)
        {
            throw new InvalidOperationException($"System-seeded payment method '{Code}' cannot be deleted. Deactivate it instead.");
        }

        if (IsDefault)
        {
            throw new InvalidOperationException("Cannot delete the default payment method.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"PaymentMethod '{ReferenceId}' has already been deleted.");
        }
    }
}
