using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public sealed partial class WorkRelationship
{
    public WorkRelationshipPeriod ConfirmProbation(
        string personRefId,
        DateTimeOffset effectiveDateUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        var utc = effectiveDateUtc.ToUniversalTime();
        if (utc < HireDate)
        {
            throw new InvalidOperationException("Probation confirmation date cannot be earlier than HireDate.");
        }

        ProbationEndDate = utc;
        return TransitionStatusInternal(personRefId, WorkRelationshipStatus.Active, utc, reason ?? "Probation confirmed", currentClockUtc);
    }

    public void ExtendProbation(DateTimeOffset newProbationEndDateUtc)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        var utc = newProbationEndDateUtc.ToUniversalTime();
        if (utc <= HireDate || (ProbationEndDate.HasValue && utc <= ProbationEndDate.Value))
        {
            throw new InvalidOperationException("Extended ProbationEndDate must be strictly after current ProbationEndDate and HireDate.");
        }

        ProbationEndDate = utc;
    }

    public WorkRelationshipPeriod StartLeaveOfAbsence(
        string personRefId,
        DateTimeOffset effectiveDateUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null) =>
        TransitionStatusInternal(personRefId, WorkRelationshipStatus.LeaveOfAbsence, effectiveDateUtc.ToUniversalTime(), reason ?? "Leave of absence", currentClockUtc);

    public WorkRelationshipPeriod ReturnFromLeave(
        string personRefId,
        DateTimeOffset effectiveDateUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null) =>
        TransitionStatusInternal(personRefId, WorkRelationshipStatus.Active, effectiveDateUtc.ToUniversalTime(), reason ?? "Returned from leave", currentClockUtc);

    public WorkRelationshipPeriod Suspend(
        string personRefId,
        DateTimeOffset effectiveDateUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null) =>
        TransitionStatusInternal(personRefId, WorkRelationshipStatus.Suspended, effectiveDateUtc.ToUniversalTime(), reason ?? "Suspended", currentClockUtc);

    public WorkRelationshipPeriod Reinstate(
        string personRefId,
        DateTimeOffset effectiveDateUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null) =>
        TransitionStatusInternal(personRefId, WorkRelationshipStatus.Active, effectiveDateUtc.ToUniversalTime(), reason ?? "Reinstated", currentClockUtc);

    public WorkRelationshipPeriod Terminate(
        string personRefId,
        string? userId,
        DateTimeOffset terminationDateUtc,
        string terminationCategory,
        string? reason = null,
        bool isEligibleForRehire = true,
        DateTimeOffset? currentClockUtc = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        var resolvedTermCategory = Contracts.Constants.TerminationCategory.FromKey(terminationCategory);
        var utcTerm = terminationDateUtc.ToUniversalTime();
        WorkRelationshipRules.ValidateLifecycleDates(HireDate, ProbationEndDate, ExpectedEndDate, utcTerm);

        var normReason = PersonRules.NormalizeOptionalText(reason, WorkRelationshipRules.MaxReasonLength, nameof(reason));
        TerminationDate = utcTerm;
        TerminationCategory = resolvedTermCategory.Key;
        TerminationReason = normReason;
        IsEligibleForRehire = isEligibleForRehire;

        var slice = InsertStatusSlice(WorkRelationshipStatus.Terminated.Key, EngagementCategory, utcTerm, normReason ?? resolvedTermCategory.Key, currentClockUtc);

        foreach (var assignment in _positionAssignments.Where(a => !a.IsDeleted && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utcTerm)))
        {
            assignment.End(utcTerm, ReferenceId, personRefId, normReason ?? "Work relationship terminated");
        }

        foreach (var schedule in _costAllocationSchedules.Where(s => !s.IsDeleted && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value > utcTerm)))
        {
            schedule.CloseAt(utcTerm, normReason ?? "Work relationship terminated");
        }

        var nowUtc = (currentClockUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        if (utcTerm <= nowUtc)
        {
            AddDomainEvent(DomainEvent.Create((eventId, ts) =>
                new WorkerTerminatedDomainEvent(
                    WorkRelationshipId: Id,
                    WorkRelationshipRefId: ReferenceId,
                    PersonId: PersonId,
                    PersonRefId: personRefId,
                    UserId: userId,
                    LegalEntityRefId: LegalEntityRefId,
                    WorkerCode: WorkerCode,
                    TerminationDateUtc: utcTerm,
                    TerminationCategory: resolvedTermCategory.Key,
                    Reason: normReason,
                    EventId: eventId,
                    OccurredOnUtc: ts)));
        }

        return slice;
    }

    public string GetStatusAsOf(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        if (CurrentStatus == WorkRelationshipStatus.CancelledHire.Key)
        {
            return WorkRelationshipStatus.CancelledHire.Key;
        }

        if (utc < OriginalHireDate)
        {
            return WorkRelationshipStatus.PendingHire.Key;
        }

        var slice = _periods
            .Where(p => !p.IsDeleted && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom))
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefault(p => p.IsEffectiveAt(utc));

        return slice?.Status ?? CurrentStatus;
    }

    public bool SyncCurrentStatusAt(DateTimeOffset clockUtc, string personRefId)
    {
        if (IsDeleted || CurrentStatus == WorkRelationshipStatus.CancelledHire.Key)
        {
            return false;
        }

        var resolved = GetStatusAsOf(clockUtc);
        var nextActive = resolved != WorkRelationshipStatus.Terminated.Key &&
                         resolved != WorkRelationshipStatus.CancelledHire.Key;

        if (string.Equals(CurrentStatus, resolved, StringComparison.Ordinal) && IsActive == nextActive)
        {
            return false;
        }

        var prev = CurrentStatus;
        CurrentStatus = resolved;
        IsActive = nextActive;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerStatusChangedDomainEvent(
                WorkRelationshipId: Id,
                WorkRelationshipRefId: ReferenceId,
                PersonId: PersonId,
                PersonRefId: personRefId,
                LegalEntityRefId: LegalEntityRefId,
                WorkerCode: WorkerCode,
                PreviousStatus: prev,
                NewStatus: CurrentStatus,
                EffectiveDateUtc: clockUtc.ToUniversalTime(),
                EventId: eventId,
                OccurredOnUtc: ts)));

        return true;
    }

    private WorkRelationshipPeriod TransitionStatusInternal(
        string personRefId,
        WorkRelationshipStatus targetStatus,
        DateTimeOffset utcEffective,
        string reason,
        DateTimeOffset? currentClockUtc)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        if (utcEffective < HireDate)
        {
            throw new InvalidOperationException($"Status transition effective date '{utcEffective:O}' cannot precede HireDate '{HireDate:O}'.");
        }

        return InsertStatusSlice(targetStatus.Key, EngagementCategory, utcEffective, reason, currentClockUtc, personRefId);
    }

    private WorkRelationshipPeriod InsertStatusSlice(
        string statusKey,
        string engagementCategoryKey,
        DateTimeOffset utcFrom,
        string? reason,
        DateTimeOffset? currentClockUtc,
        string? personRefIdForEvent = null)
    {
        var activeSlices = _periods
            .Where(p => !p.IsDeleted && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom))
            .OrderBy(p => p.EffectiveFrom)
            .ToList();

        var exactMatch = activeSlices.FirstOrDefault(p => p.EffectiveFrom == utcFrom);
        if (exactMatch is not null)
        {
            exactMatch.CancelScheduled();
            activeSlices.Remove(exactMatch);
        }

        var nextSlice = activeSlices.FirstOrDefault(p => p.EffectiveFrom > utcFrom);
        var containingSlice = activeSlices.LastOrDefault(p =>
            p.EffectiveFrom < utcFrom && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > utcFrom));

        containingSlice?.CloseAt(utcFrom);

        var newSlice = WorkRelationshipPeriod.Create(
            workRelationshipId: Id,
            status: statusKey,
            engagementCategory: engagementCategoryKey,
            effectiveFromUtc: utcFrom,
            effectiveToUtc: statusKey == WorkRelationshipStatus.Terminated.Key ? null : nextSlice?.EffectiveFrom,
            reasonCode: reason);

        if (statusKey == WorkRelationshipStatus.Terminated.Key)
        {
            foreach (var future in activeSlices.Where(p => p.EffectiveFrom > utcFrom))
            {
                future.CancelScheduled();
            }
        }

        _periods.Add(newSlice);

        var nowUtc = (currentClockUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var prevStatus = CurrentStatus;
        var resolvedNow = GetStatusAsOf(nowUtc);
        CurrentStatus = resolvedNow;
        IsActive = resolvedNow != WorkRelationshipStatus.Terminated.Key &&
                   resolvedNow != WorkRelationshipStatus.CancelledHire.Key;

        if (personRefIdForEvent is not null && !string.Equals(prevStatus, CurrentStatus, StringComparison.Ordinal))
        {
            AddDomainEvent(DomainEvent.Create((eventId, ts) =>
                new WorkerStatusChangedDomainEvent(
                    WorkRelationshipId: Id,
                    WorkRelationshipRefId: ReferenceId,
                    PersonId: PersonId,
                    PersonRefId: personRefIdForEvent,
                    LegalEntityRefId: LegalEntityRefId,
                    WorkerCode: WorkerCode,
                    PreviousStatus: prevStatus,
                    NewStatus: CurrentStatus,
                    EffectiveDateUtc: utcFrom,
                    EventId: eventId,
                    OccurredOnUtc: ts)));
        }

        return newSlice;
    }
}
