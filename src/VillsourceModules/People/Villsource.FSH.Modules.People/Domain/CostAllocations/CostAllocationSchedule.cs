using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.CostAllocations;

public sealed partial class CostAllocationSchedule : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<CostAllocationLine> _lines = [];

    private CostAllocationSchedule() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid WorkRelationshipId { get; private set; }
    public Guid PersonId { get; private set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? Reason { get; private set; }
    public Guid? SourceTransactionId { get; private set; }

    public IReadOnlyCollection<CostAllocationLine> Lines => _lines.AsReadOnly();

    internal static CostAllocationSchedule Create(
        Guid workRelationshipId,
        string workRelationshipRefId,
        Guid personId,
        string personRefId,
        string legalEntityRefId,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo,
        IReadOnlyCollection<(string CostCenterRefId, string CostCenterCode, decimal Percentage)> lines,
        string? reason = null,
        Guid? sourceTransactionId = null)
    {
        CostAllocationRules.ValidateLines(lines);
        var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(effectiveFrom, effectiveTo);

        var schedule = new CostAllocationSchedule
        {
            Id = Guid.CreateVersion7(),
            WorkRelationshipId = workRelationshipId,
            PersonId = personId,
            EffectiveFrom = utcFrom,
            EffectiveTo = utcTo,
            Reason = PersonRules.NormalizeOptionalText(reason, CostAllocationRules.MaxReasonLength, nameof(reason)),
            SourceTransactionId = sourceTransactionId
        };

        foreach (var line in lines)
        {
            schedule._lines.Add(CostAllocationLine.Create(schedule.Id, line.CostCenterRefId, line.CostCenterCode, line.Percentage));
        }

        schedule.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerCostAllocationScheduledDomainEvent(
                ScheduleId: schedule.Id,
                ScheduleRefId: schedule.ReferenceId,
                WorkRelationshipRefId: workRelationshipRefId,
                PersonRefId: personRefId,
                LegalEntityRefId: legalEntityRefId,
                EffectiveFromUtc: schedule.EffectiveFrom,
                EffectiveToUtc: schedule.EffectiveTo,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return schedule;
    }

    public void CloseAt(DateTimeOffset effectiveToUtc, string? reason = null)
    {
        if (IsDeleted) return;
        var utc = effectiveToUtc.ToUniversalTime();
        EffectiveTo = utc <= EffectiveFrom ? EffectiveFrom : utc;

        if (!string.IsNullOrWhiteSpace(reason))
        {
            Reason = PersonRules.NormalizeOptionalText(reason, CostAllocationRules.MaxReasonLength, nameof(reason));
        }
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

    public bool OverlapsWith(DateTimeOffset fromUtc, DateTimeOffset? toUtc) =>
        !IsDeleted &&
        (!EffectiveTo.HasValue || EffectiveTo.Value > EffectiveFrom) &&
        PositionAssignmentRules.WindowsOverlap(EffectiveFrom, EffectiveTo, fromUtc.ToUniversalTime(), toUtc?.ToUniversalTime());
}
