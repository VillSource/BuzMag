using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.CostAllocations;

public static class CostAllocationRules
{
    public const int MaxCodeLength = 64;
    public const int MaxReasonLength = 500;
    public const decimal ExpectedTotalPercentage = 100.00m;

    public static void ValidateLines(IReadOnlyCollection<(string CostCenterRefId, string CostCenterCode, decimal Percentage)> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.Count == 0)
        {
            throw new ArgumentException("A cost allocation schedule must contain at least one Cost Center line.", nameof(lines));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        decimal total = 0m;

        foreach (var (refId, code, pct) in lines)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(refId);
            ArgumentException.ThrowIfNullOrWhiteSpace(code);

            if (!seen.Add(refId.Trim()))
            {
                throw new InvalidOperationException($"Duplicate Cost Center '{refId}' in cost allocation schedule.");
            }

            if (pct <= 0m || pct > 100m)
            {
                throw new ArgumentOutOfRangeException(nameof(lines), "Each Cost Center allocation line percentage must be between 0.01 and 100.00.");
            }

            total += decimal.Round(pct, 2);
        }

        if (total != ExpectedTotalPercentage)
        {
            throw new InvalidOperationException($"Cost Center allocation percentages must sum to exactly 100.00% (actual: {total:F2}%).");
        }
    }
}

public sealed record WorkerCostAllocationScheduledDomainEvent(
    Guid ScheduleId,
    string ScheduleRefId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed partial class CostAllocationLine : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private CostAllocationLine() { }

    public Guid ScheduleId { get; private set; }
    public string CostCenterRefId { get; private set; } = default!;
    public string CostCenterCode { get; private set; } = default!;
    public decimal Percentage { get; private set; }

    internal static CostAllocationLine Create(
        Guid scheduleId,
        string costCenterRefId,
        string costCenterCode,
        decimal percentage) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            ScheduleId = scheduleId,
            CostCenterRefId = costCenterRefId.Trim(),
            CostCenterCode = PersonRules.NormalizeRequiredText(costCenterCode, nameof(costCenterCode), CostAllocationRules.MaxCodeLength),
            Percentage = decimal.Round(percentage, 2)
        };
}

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
        if (utc <= EffectiveFrom)
        {
            EffectiveTo = EffectiveFrom;
        }
        else
        {
            EffectiveTo = utc;
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            Reason = PersonRules.NormalizeOptionalText(reason, CostAllocationRules.MaxReasonLength, nameof(reason));
        }
    }

    internal void AttachTransaction(Guid transactionId) => SourceTransactionId = transactionId;

    internal void CancelScheduled()
    {
        if (IsDeleted) return;
        var now = DateTimeOffset.UtcNow;
        IsDeleted = true;
        DeletedOnUtc = now;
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
