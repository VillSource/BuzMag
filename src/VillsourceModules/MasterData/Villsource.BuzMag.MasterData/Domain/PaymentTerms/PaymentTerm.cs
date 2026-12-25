using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.PaymentTerms;

public sealed partial class PaymentTerm : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private PaymentTerm() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public int NetDays { get; private set; }
    public bool EndOfMonth { get; private set; }
    public int? CutoffDayOfMonth { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public int DiscountDays { get; private set; }
    public bool IsCashOnDelivery { get; private set; }
    public bool IsDefault { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static PaymentTerm Create(
        string code,
        string name,
        string internationalName,
        int netDays = 0,
        bool endOfMonth = false,
        int? cutoffDayOfMonth = null,
        decimal discountPercent = 0m,
        int discountDays = 0,
        bool isCashOnDelivery = false,
        bool isDefault = false,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 30);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ValidateTerm(netDays, cutoffDayOfMonth, discountPercent, discountDays);
        if (isDefault && !isActive)
        {
            throw new InvalidOperationException("Cannot create an inactive payment term as default.");
        }

        return new PaymentTerm
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            NetDays = netDays,
            EndOfMonth = endOfMonth,
            CutoffDayOfMonth = cutoffDayOfMonth,
            DiscountPercent = discountPercent,
            DiscountDays = discountDays,
            IsCashOnDelivery = isCashOnDelivery,
            IsDefault = isDefault,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        int netDays,
        bool endOfMonth,
        int? cutoffDayOfMonth,
        decimal discountPercent,
        int discountDays,
        bool isCashOnDelivery,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ValidateTerm(netDays, cutoffDayOfMonth, discountPercent, discountDays);

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        NetDays = netDays;
        EndOfMonth = endOfMonth;
        CutoffDayOfMonth = cutoffDayOfMonth;
        DiscountPercent = discountPercent;
        DiscountDays = discountDays;
        IsCashOnDelivery = isCashOnDelivery;
        SortOrder = sortOrder;
    }

    public (DateOnly DueDate, DateOnly? EarlyDiscountDueDate) CalculateDueDates(DateOnly documentDate)
    {
        DateOnly anchorDate = documentDate;
        if (EndOfMonth)
        {
            if (CutoffDayOfMonth.HasValue && documentDate.Day > CutoffDayOfMonth.Value)
            {
                anchorDate = anchorDate.AddMonths(1);
            }

            int lastDay = DateTime.DaysInMonth(anchorDate.Year, anchorDate.Month);
            anchorDate = new DateOnly(anchorDate.Year, anchorDate.Month, lastDay);
        }

        DateOnly dueDate = anchorDate.AddDays(NetDays);
        DateOnly? discountDueDate = DiscountPercent > 0m && DiscountDays > 0
            ? documentDate.AddDays(DiscountDays)
            : null;

        return (dueDate, discountDueDate);
    }

    public void SetDefault(bool isDefault)
    {
        EnsureNotDeleted();
        if (isDefault && !IsActive)
        {
            throw new InvalidOperationException("Cannot set an inactive payment term as default.");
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
            throw new InvalidOperationException("Cannot deactivate the default payment term.");
        }

        IsActive = false;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        if (IsSystemSeeded)
        {
            throw new InvalidOperationException($"System-seeded payment term '{Code}' cannot be deleted. Deactivate it instead.");
        }

        if (IsDefault)
        {
            throw new InvalidOperationException("Cannot delete the default payment term.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private static void ValidateTerm(int netDays, int? cutoffDayOfMonth, decimal discountPercent, int discountDays)
    {
        if (netDays < 0) throw new ArgumentOutOfRangeException(nameof(netDays), "NetDays cannot be negative.");
        if (cutoffDayOfMonth is < 1 or > 31)
        {
            throw new ArgumentOutOfRangeException(nameof(cutoffDayOfMonth), "CutoffDayOfMonth must be between 1 and 31.");
        }

        if (discountPercent is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(discountPercent), "DiscountPercent must be between 0 and 100.");
        }

        if (discountDays < 0) throw new ArgumentOutOfRangeException(nameof(discountDays), "DiscountDays cannot be negative.");
        if (discountDays > netDays)
        {
            throw new InvalidOperationException("DiscountDays cannot exceed NetDays.");
        }
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"PaymentTerm '{ReferenceId}' has already been deleted.");
        }
    }
}
