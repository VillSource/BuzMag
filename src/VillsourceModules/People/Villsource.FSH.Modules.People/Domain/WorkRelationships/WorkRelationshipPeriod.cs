using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public sealed partial class WorkRelationshipPeriod : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private WorkRelationshipPeriod() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid WorkRelationshipId { get; private set; }
    public string Status { get; private set; } = default!;
    public string EngagementCategory { get; private set; } = default!;
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? ReasonCode { get; private set; }
    public Guid? SourceTransactionId { get; private set; }

    internal static WorkRelationshipPeriod Create(
        Guid workRelationshipId,
        string status,
        string engagementCategory,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null,
        string? reasonCode = null,
        Guid? sourceTransactionId = null)
    {
        var resolvedStatus = WorkRelationshipStatus.FromKey(status);
        var resolvedCategory = Contracts.Constants.EngagementCategory.FromKey(engagementCategory);
        var from = effectiveFromUtc.ToUniversalTime();
        var to = effectiveToUtc?.ToUniversalTime();

        if (to.HasValue && to.Value <= from)
        {
            throw new ArgumentException("EffectiveTo must be strictly after EffectiveFrom for status periods.", nameof(effectiveToUtc));
        }

        return new WorkRelationshipPeriod
        {
            Id = Guid.CreateVersion7(),
            WorkRelationshipId = workRelationshipId,
            Status = resolvedStatus.Key,
            EngagementCategory = resolvedCategory.Key,
            EffectiveFrom = from,
            EffectiveTo = to,
            ReasonCode = PersonRules.NormalizeOptionalText(reasonCode, WorkRelationshipRules.MaxReasonLength, nameof(reasonCode)),
            SourceTransactionId = sourceTransactionId
        };
    }

    internal void CloseAt(DateTimeOffset effectiveToUtc)
    {
        var utc = effectiveToUtc.ToUniversalTime();
        EffectiveTo = utc <= EffectiveFrom ? EffectiveFrom : utc;
    }

    internal void AttachTransaction(Guid transactionId) => SourceTransactionId = transactionId;

    internal void CancelScheduled()
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    public bool IsEffectiveAt(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        return !IsDeleted &&
               (!EffectiveTo.HasValue || EffectiveTo.Value > EffectiveFrom) &&
               EffectiveFrom <= utc &&
               (!EffectiveTo.HasValue || EffectiveTo.Value > utc);
    }
}
