using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.LeavePolicies;

public sealed partial class LeavePolicy : AggregateRoot<LeavePolicyId>, IAuditableEntity, ISoftDeletable
{
    private readonly List<LeaveEntitlementRule> _entitlementRules = [];

    private LeavePolicy() { }

    public LeavePolicyRefId ReferenceId { get; private set; }
    public LeaveTypeId LeaveTypeId { get; private set; }
    public LeaveCode Code { get; private set; }
    public string Name { get; private set; } = default!;
    public AccrualType AccrualType { get; private set; } = AccrualType.UpfrontYearly;
    public LeaveUnits MaxCarryOverDays { get; private set; } = LeaveUnits.Zero;
    public int? CarryOverExpiryMonths { get; private set; }
    public bool BlockOnUnscheduledDay { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<LeaveEntitlementRule> EntitlementRules => _entitlementRules.AsReadOnly();

    public static LeavePolicy Create(CreateLeavePolicySpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(spec.AccrualType);

        return new LeavePolicy
        {
            Id = LeavePolicyId.NewV7(),
            ReferenceId = LeavePolicyRefId.Next(),
            LeaveTypeId = spec.LeaveTypeId,
            Code = spec.Code,
            Name = DomainText.Required(spec.Name, LeaveRules.MaxNameLength),
            AccrualType = spec.AccrualType,
            MaxCarryOverDays = spec.CarryOver.MaxCarryOverDays,
            CarryOverExpiryMonths = spec.CarryOver.CarryOverExpiryMonths,
            BlockOnUnscheduledDay = spec.BlockOnUnscheduledDay,
            IsActive = true
        };
    }

    public void Update(UpdateLeavePolicySpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(spec.AccrualType);

        Name = DomainText.Required(spec.Name, LeaveRules.MaxNameLength);
        AccrualType = spec.AccrualType;
        MaxCarryOverDays = spec.CarryOver.MaxCarryOverDays;
        CarryOverExpiryMonths = spec.CarryOver.CarryOverExpiryMonths;
        BlockOnUnscheduledDay = spec.BlockOnUnscheduledDay;
    }

    public void ReplaceEntitlementRules(IEnumerable<EntitlementRuleSpec> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var materializedSpecs = rules.ToList();
        EnsureNoOverlappingTenureRanges(materializedSpecs);

        var materialized = materializedSpecs
            .Select(r => LeaveEntitlementRule.Create(Id, r.TenureRange, r.EntitlementUnits))
            .ToList();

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

    private static void EnsureNoOverlappingTenureRanges(IReadOnlyList<EntitlementRuleSpec> rules)
    {
        var ordered = rules.OrderBy(r => r.TenureRange.MinMonths.Value).ToList();
        for (int i = 1; i < ordered.Count; i++)
        {
            if (ordered[i - 1].TenureRange.OverlapsWith(ordered[i].TenureRange))
            {
                throw new ArgumentException("Entitlement rules cannot have overlapping tenure ranges.", nameof(rules));
            }
        }
    }
}
