using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public sealed partial class WorkRelationship
{
    public CostAllocationSchedule ScheduleCostAllocation(
        string personRefId,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc,
        IReadOnlyCollection<(string CostCenterRefId, string CostCenterCode, decimal Percentage)> lines,
        string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(effectiveFromUtc, effectiveToUtc);
        if (utcFrom < HireDate)
        {
            throw new InvalidOperationException("Cost allocation schedule EffectiveFrom cannot be earlier than HireDate.");
        }

        var conflictingFuture = _costAllocationSchedules.FirstOrDefault(s =>
            !s.IsDeleted &&
            (!s.EffectiveTo.HasValue || s.EffectiveTo.Value > s.EffectiveFrom) &&
            s.EffectiveFrom >= utcFrom &&
            (!utcTo.HasValue || s.EffectiveFrom < utcTo.Value));

        if (conflictingFuture is not null)
        {
            throw new InvalidOperationException(
                $"A cost allocation schedule starting at '{conflictingFuture.EffectiveFrom:O}' overlaps the requested range.");
        }

        var containing = _costAllocationSchedules.FirstOrDefault(s => s.IsEffectiveAt(utcFrom) && s.EffectiveFrom < utcFrom);
        containing?.CloseAt(utcFrom);

        var schedule = CostAllocationSchedule.Create(
            workRelationshipId: Id,
            workRelationshipRefId: ReferenceId,
            personId: PersonId,
            personRefId: personRefId,
            legalEntityRefId: LegalEntityRefId,
            effectiveFrom: utcFrom,
            effectiveTo: utcTo ?? TerminationDate,
            lines: lines,
            reason: reason);

        _costAllocationSchedules.Add(schedule);
        return schedule;
    }

    public CostAllocationSchedule? GetCostAllocationAsOf(DateTimeOffset asOfUtc) =>
        _costAllocationSchedules
            .Where(s => s.IsEffectiveAt(asOfUtc))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault();
}
