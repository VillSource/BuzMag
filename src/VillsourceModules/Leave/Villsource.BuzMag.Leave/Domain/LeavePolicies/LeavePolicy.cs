using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.LeavePolicies;

public sealed partial class LeavePolicy : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<LeaveEntitlementRule> _entitlementRules = [];

    private LeavePolicy() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid LeaveTypeId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public AccrualType AccrualType { get; private set; } = AccrualType.UpfrontYearly;
    public decimal MaxCarryOverDays { get; private set; }
    public int? CarryOverExpiryMonths { get; private set; }
    public bool BlockOnUnscheduledDay { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<LeaveEntitlementRule> EntitlementRules => _entitlementRules.AsReadOnly();

    public static LeavePolicy Create(
        Guid leaveTypeId,
        string code,
        string name,
        AccrualType accrualType,
        decimal maxCarryOverDays = 0m,
        int? carryOverExpiryMonths = null,
        bool blockOnUnscheduledDay = true)
    {
        if (leaveTypeId == Guid.Empty)
        {
            throw new ArgumentException("LeaveTypeId is required.", nameof(leaveTypeId));
        }

        ArgumentNullException.ThrowIfNull(accrualType);
        ValidateCarryOver(maxCarryOverDays, carryOverExpiryMonths);

        return new LeavePolicy
        {
            Id = Guid.CreateVersion7(),
            LeaveTypeId = leaveTypeId,
            Code = LeaveRules.NormalizeCode(code, nameof(code)),
            Name = LeaveRules.NormalizeRequiredText(name, nameof(name), LeaveRules.MaxNameLength),
            AccrualType = accrualType,
            MaxCarryOverDays = maxCarryOverDays,
            CarryOverExpiryMonths = carryOverExpiryMonths,
            BlockOnUnscheduledDay = blockOnUnscheduledDay,
            IsActive = true
        };
    }

    public void Update(
        string name,
        AccrualType accrualType,
        decimal maxCarryOverDays,
        int? carryOverExpiryMonths,
        bool blockOnUnscheduledDay)
    {
        ArgumentNullException.ThrowIfNull(accrualType);
        ValidateCarryOver(maxCarryOverDays, carryOverExpiryMonths);

        Name = LeaveRules.NormalizeRequiredText(name, nameof(name), LeaveRules.MaxNameLength);
        AccrualType = accrualType;
        MaxCarryOverDays = maxCarryOverDays;
        CarryOverExpiryMonths = carryOverExpiryMonths;
        BlockOnUnscheduledDay = blockOnUnscheduledDay;
    }

    public void ReplaceEntitlementRules(IEnumerable<(int MinTenureMonths, int? MaxTenureMonths, decimal EntitlementUnits)> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var materialized = rules.Select(r => LeaveEntitlementRule.Create(Id, r.MinTenureMonths, r.MaxTenureMonths, r.EntitlementUnits)).ToList();
        _entitlementRules.Clear();
        _entitlementRules.AddRange(materialized);
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        IsActive = false;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    private static void ValidateCarryOver(decimal maxCarryOverDays, int? carryOverExpiryMonths)
    {
        if (maxCarryOverDays < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCarryOverDays), "MaxCarryOverDays cannot be negative.");
        }

        if (carryOverExpiryMonths is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carryOverExpiryMonths), "CarryOverExpiryMonths must be greater than zero when specified.");
        }
    }
}
