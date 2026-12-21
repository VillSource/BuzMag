using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public sealed partial class WorkRelationship : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<WorkRelationshipPeriod> _periods = [];
    private readonly List<PositionAssignment> _positionAssignments = [];
    private readonly List<CostAllocationSchedule> _costAllocationSchedules = [];

    private WorkRelationship() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public Person? Person { get; }

    public string LegalEntityRefId { get; private set; } = default!;
    public string WorkerCode { get; private set; } = default!;
    public string WorkerType { get; private set; } = Contracts.Constants.WorkerType.Employee.Key;
    public string EngagementCategory { get; private set; } = Contracts.Constants.EngagementCategory.FullTime.Key;
    public string? AgencyVendorRefId { get; private set; }

    public string CurrentStatus { get; private set; } = WorkRelationshipStatus.Active.Key;
    public DateTimeOffset OriginalHireDate { get; private set; }
    public DateTimeOffset HireDate { get; private set; }
    public DateTimeOffset? ProbationEndDate { get; private set; }
    public DateTimeOffset? ExpectedEndDate { get; private set; }
    public DateTimeOffset? TerminationDate { get; private set; }
    public string? TerminationCategory { get; private set; }
    public string? TerminationReason { get; private set; }
    public int? NoticePeriodDays { get; private set; }
    public bool? IsEligibleForRehire { get; private set; }
    public bool IsPrimaryRelationship { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<WorkRelationshipPeriod> Periods => _periods.AsReadOnly();
    public IReadOnlyCollection<PositionAssignment> PositionAssignments => _positionAssignments.AsReadOnly();
    public IReadOnlyCollection<CostAllocationSchedule> CostAllocationSchedules => _costAllocationSchedules.AsReadOnly();

    public static WorkRelationship Hire(
        Guid personId,
        string personRefId,
        string legalEntityRefId,
        string workerCode,
        string workerType,
        string engagementCategory,
        DateTimeOffset hireDateUtc,
        bool hasProbation = false,
        DateTimeOffset? probationEndDateUtc = null,
        DateTimeOffset? expectedEndDateUtc = null,
        int? noticePeriodDays = null,
        string? agencyVendorRefId = null,
        bool isPrimaryRelationship = true,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null)
    {
        if (personId == Guid.Empty) throw new ArgumentException("PersonId cannot be empty.", nameof(personId));
        ArgumentException.ThrowIfNullOrWhiteSpace(personRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);

        if (noticePeriodDays.HasValue && noticePeriodDays.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(noticePeriodDays), "NoticePeriodDays cannot be negative.");
        }

        var normCode = WorkRelationshipRules.NormalizeAndValidateWorkerCode(workerCode);
        var resolvedType = Contracts.Constants.WorkerType.FromKey(workerType);
        var resolvedCategory = Contracts.Constants.EngagementCategory.FromKey(engagementCategory);

        var utcHire = hireDateUtc.ToUniversalTime();
        var utcProbation = probationEndDateUtc?.ToUniversalTime();
        var utcExpectedEnd = expectedEndDateUtc?.ToUniversalTime();
        WorkRelationshipRules.ValidateLifecycleDates(utcHire, utcProbation, utcExpectedEnd, null);

        var nowUtc = (currentClockUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var operationalStatus = hasProbation || (utcProbation.HasValue && utcProbation.Value > utcHire)
            ? WorkRelationshipStatus.Probation
            : WorkRelationshipStatus.Active;

        var currentDenormStatus = utcHire > nowUtc
            ? WorkRelationshipStatus.PendingHire
            : operationalStatus;

        var wr = new WorkRelationship
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            LegalEntityRefId = legalEntityRefId.Trim(),
            WorkerCode = normCode,
            WorkerType = resolvedType.Key,
            EngagementCategory = resolvedCategory.Key,
            AgencyVendorRefId = PersonRules.NormalizeOptionalText(agencyVendorRefId, VillsourceId.KeySizes, nameof(agencyVendorRefId)),
            CurrentStatus = currentDenormStatus.Key,
            OriginalHireDate = utcHire,
            HireDate = utcHire,
            ProbationEndDate = utcProbation,
            ExpectedEndDate = utcExpectedEnd,
            NoticePeriodDays = noticePeriodDays,
            IsPrimaryRelationship = isPrimaryRelationship,
            IsActive = currentDenormStatus != WorkRelationshipStatus.Terminated &&
                       currentDenormStatus != WorkRelationshipStatus.CancelledHire
        };

        var period = WorkRelationshipPeriod.Create(
            workRelationshipId: wr.Id,
            status: operationalStatus.Key,
            engagementCategory: resolvedCategory.Key,
            effectiveFromUtc: utcHire,
            reasonCode: reason ?? "Initial hire");

        wr._periods.Add(period);

        wr.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerHiredDomainEvent(
                WorkRelationshipId: wr.Id,
                WorkRelationshipRefId: wr.ReferenceId,
                PersonId: wr.PersonId,
                PersonRefId: personRefId.Trim(),
                LegalEntityRefId: wr.LegalEntityRefId,
                WorkerCode: wr.WorkerCode,
                WorkerType: wr.WorkerType,
                EngagementCategory: wr.EngagementCategory,
                Status: wr.CurrentStatus,
                EffectiveDateUtc: utcHire,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return wr;
    }

    public WorkRelationshipPeriod Rehire(
        string personRefId,
        string engagementCategory,
        DateTimeOffset rehireDateUtc,
        bool hasProbation = false,
        DateTimeOffset? probationEndDateUtc = null,
        DateTimeOffset? expectedEndDateUtc = null,
        int? noticePeriodDays = null,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null)
    {
        EnsureNotDeleted();

        if (CurrentStatus != WorkRelationshipStatus.Terminated.Key)
        {
            throw new InvalidOperationException("Only a TERMINATED work relationship can be rehired.");
        }

        if (IsEligibleForRehire == false)
        {
            throw new InvalidOperationException($"Work relationship '{ReferenceId}' is marked ineligible for rehire.");
        }

        var resolvedCategory = Contracts.Constants.EngagementCategory.FromKey(engagementCategory);
        var utcRehire = rehireDateUtc.ToUniversalTime();
        if (TerminationDate.HasValue && utcRehire < TerminationDate.Value)
        {
            throw new InvalidOperationException("Rehire date cannot be earlier than the previous termination date.");
        }

        var utcProbation = probationEndDateUtc?.ToUniversalTime();
        var utcExpected = expectedEndDateUtc?.ToUniversalTime();
        WorkRelationshipRules.ValidateLifecycleDates(utcRehire, utcProbation, utcExpected, null);

        var operationalStatus = hasProbation || (utcProbation.HasValue && utcProbation.Value > utcRehire)
            ? WorkRelationshipStatus.Probation
            : WorkRelationshipStatus.Active;

        // OriginalHireDate is intentionally preserved across rehires!
        HireDate = utcRehire;
        ProbationEndDate = utcProbation;
        ExpectedEndDate = utcExpected;
        NoticePeriodDays = noticePeriodDays;
        EngagementCategory = resolvedCategory.Key;
        TerminationDate = null;
        TerminationCategory = null;
        TerminationReason = null;
        IsEligibleForRehire = null;

        var slice = InsertStatusSlice(operationalStatus.Key, resolvedCategory.Key, utcRehire, reason ?? "Rehire", currentClockUtc);

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerHiredDomainEvent(
                WorkRelationshipId: Id,
                WorkRelationshipRefId: ReferenceId,
                PersonId: PersonId,
                PersonRefId: personRefId,
                LegalEntityRefId: LegalEntityRefId,
                WorkerCode: WorkerCode,
                WorkerType: WorkerType,
                EngagementCategory: EngagementCategory,
                Status: CurrentStatus,
                EffectiveDateUtc: utcRehire,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return slice;
    }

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

    public bool UpdateTerms(
        string engagementCategory,
        DateTimeOffset effectiveDateUtc,
        DateTimeOffset? expectedEndDateUtc,
        int? noticePeriodDays,
        string? agencyVendorRefId,
        bool? isPrimaryRelationship,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        if (noticePeriodDays.HasValue && noticePeriodDays.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(noticePeriodDays), "NoticePeriodDays cannot be negative.");
        }

        var resolvedCategory = Contracts.Constants.EngagementCategory.FromKey(engagementCategory);
        var utcExpected = expectedEndDateUtc?.ToUniversalTime();
        WorkRelationshipRules.ValidateLifecycleDates(HireDate, ProbationEndDate, utcExpected, TerminationDate);

        var normVendor = PersonRules.NormalizeOptionalText(agencyVendorRefId, VillsourceId.KeySizes, nameof(agencyVendorRefId));
        var nextPrimary = isPrimaryRelationship ?? IsPrimaryRelationship;

        var categoryChanged = !string.Equals(EngagementCategory, resolvedCategory.Key, StringComparison.Ordinal);

        if (!categoryChanged &&
            ExpectedEndDate == utcExpected &&
            NoticePeriodDays == noticePeriodDays &&
            string.Equals(AgencyVendorRefId, normVendor, StringComparison.Ordinal) &&
            IsPrimaryRelationship == nextPrimary)
        {
            return false;
        }

        EngagementCategory = resolvedCategory.Key;
        ExpectedEndDate = utcExpected;
        NoticePeriodDays = noticePeriodDays;
        AgencyVendorRefId = normVendor;
        IsPrimaryRelationship = nextPrimary;

        if (categoryChanged)
        {
            var statusAtDate = GetStatusAsOf(effectiveDateUtc);
            InsertStatusSlice(statusAtDate, resolvedCategory.Key, effectiveDateUtc.ToUniversalTime(), reason ?? "Engagement terms updated", currentClockUtc);
        }

        return true;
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

        // Close any assignments and cost schedules extending beyond utcTerm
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

    public void CancelPreHire(string personRefId, string? reason = null)
    {
        EnsureNotDeleted();
        if (CurrentStatus != WorkRelationshipStatus.PendingHire.Key)
        {
            throw new InvalidOperationException("CancelPreHire is only valid for relationships in PENDING_HIRE status.");
        }

        var previous = CurrentStatus;
        CurrentStatus = WorkRelationshipStatus.CancelledHire.Key;
        IsActive = false;
        TerminationReason = PersonRules.NormalizeOptionalText(reason, WorkRelationshipRules.MaxReasonLength, nameof(reason));

        foreach (var p in _periods.Where(x => !x.IsDeleted))
        {
            p.CancelScheduled();
        }

        foreach (var a in _positionAssignments.Where(x => !x.IsDeleted))
        {
            a.CancelScheduled();
        }

        foreach (var c in _costAllocationSchedules.Where(x => !x.IsDeleted))
        {
            c.CancelScheduled();
        }

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerStatusChangedDomainEvent(
                WorkRelationshipId: Id,
                WorkRelationshipRefId: ReferenceId,
                PersonId: PersonId,
                PersonRefId: personRefId,
                LegalEntityRefId: LegalEntityRefId,
                WorkerCode: WorkerCode,
                PreviousStatus: previous,
                NewStatus: CurrentStatus,
                EffectiveDateUtc: DateTimeOffset.UtcNow,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    // ── Position Assignment Aggregate Operations ──────────────────────────────

    public PositionAssignment AssignPosition(
        string personRefId,
        string orgUnitRefId,
        string positionRefId,
        string positionCode,
        string positionTitle,
        string assignmentType,
        bool isPrimary,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null,
        decimal ftePercentage = 100m,
        string? defaultCostCenterRefId = null,
        string? workLocationTaxBranchRefId = null,
        string? reason = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        var resolvedType = PositionAssignmentType.FromKey(assignmentType);
        if (resolvedType == PositionAssignmentType.Primary)
        {
            isPrimary = true;
        }

        var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(effectiveFromUtc, effectiveToUtc);

        if (utcFrom < HireDate)
        {
            throw new InvalidOperationException("Position assignment EffectiveFrom cannot be earlier than the work relationship HireDate.");
        }

        if (isPrimary)
        {
            var overlappingPrimary = _positionAssignments.FirstOrDefault(a =>
                a.IsPrimary && a.OverlapsWith(utcFrom, utcTo));

            if (overlappingPrimary is not null)
            {
                throw new InvalidOperationException(
                    $"Worker already has a primary position assignment ('{overlappingPrimary.PositionCode}') overlapping [{utcFrom:O}, {utcTo?.ToString("O") ?? "open"}). Use TransferPrimaryPosition to hand off primary seats.");
            }
        }

        // Prevent duplicate overlapping assignment to the exact same position & type
        if (_positionAssignments.Any(a =>
                a.PositionRefId == positionRefId.Trim() &&
                a.AssignmentType == resolvedType.Key &&
                a.OverlapsWith(utcFrom, utcTo)))
        {
            throw new InvalidOperationException(
                $"An overlapping '{resolvedType.Key}' assignment for position '{positionCode}' already exists on this work relationship.");
        }

        // Check combined FTE across headcount-consuming assignments at the start boundary
        if (resolvedType.ConsumesHeadcountByDefault)
        {
            var concurrentFte = _positionAssignments
                .Where(a => a.ConsumesHeadcount && a.IsEffectiveAt(utcFrom))
                .Sum(a => a.FtePercentage);

            if (concurrentFte + ftePercentage > PositionAssignmentRules.MaxCombinedWorkerFte)
            {
                throw new InvalidOperationException(
                    $"Combined FTE across concurrent positions would exceed {PositionAssignmentRules.MaxCombinedWorkerFte}% (resulting FTE: {concurrentFte + ftePercentage:F2}%).");
            }
        }

        var assignment = PositionAssignment.Create(
            workRelationshipId: Id,
            workRelationshipRefId: ReferenceId,
            personId: PersonId,
            personRefId: personRefId,
            legalEntityRefId: LegalEntityRefId,
            orgUnitRefId: orgUnitRefId,
            positionRefId: positionRefId,
            positionCode: positionCode,
            positionTitle: positionTitle,
            assignmentType: resolvedType.Key,
            isPrimary: isPrimary,
            effectiveFrom: utcFrom,
            effectiveTo: utcTo,
            ftePercentage: ftePercentage,
            defaultCostCenterRefId: defaultCostCenterRefId,
            workLocationTaxBranchRefId: workLocationTaxBranchRefId,
            reason: reason);

        _positionAssignments.Add(assignment);
        return assignment;
    }

    public (PositionAssignment? ClosedPreviousPrimary, PositionAssignment NewPrimary) TransferPrimaryPosition(
        string personRefId,
        string newOrgUnitRefId,
        string newPositionRefId,
        string newPositionCode,
        string newPositionTitle,
        DateTimeOffset effectiveDateUtc,
        decimal ftePercentage = 100m,
        string? newDefaultCostCenterRefId = null,
        string? workLocationTaxBranchRefId = null,
        string? reason = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();
        ArgumentException.ThrowIfNullOrWhiteSpace(newPositionRefId);
        var utcEffective = effectiveDateUtc.ToUniversalTime();
        if (utcEffective < HireDate)
        {
            throw new InvalidOperationException("Transfer effective date cannot be earlier than HireDate.");
        }

        // Reject if there is already a future primary assignment starting at or after utcEffective
        var futurePrimary = _positionAssignments.FirstOrDefault(a =>
            !a.IsDeleted &&
            a.IsPrimary &&
            (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
            a.EffectiveFrom >= utcEffective);

        if (futurePrimary is not null)
        {
            throw new InvalidOperationException(
                $"A primary position assignment ('{futurePrimary.PositionCode}') is already scheduled on or after '{utcEffective:O}'. Cancel or adjust it first.");
        }

        var currentPrimary = _positionAssignments
            .Where(a => a.IsPrimary && a.IsEffectiveAt(utcEffective))
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefault();

        if (currentPrimary is not null &&
            string.Equals(currentPrimary.PositionRefId, newPositionRefId.Trim(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Worker is already assigned to primary position '{newPositionCode}' at '{utcEffective:O}'.");
        }

        currentPrimary?.End(utcEffective, ReferenceId, personRefId, reason ?? "Primary position transferred");

        var created = AssignPosition(
            personRefId: personRefId,
            orgUnitRefId: newOrgUnitRefId,
            positionRefId: newPositionRefId,
            positionCode: newPositionCode,
            positionTitle: newPositionTitle,
            assignmentType: PositionAssignmentType.Primary.Key,
            isPrimary: true,
            effectiveFromUtc: utcEffective,
            effectiveToUtc: TerminationDate,
            ftePercentage: ftePercentage,
            defaultCostCenterRefId: newDefaultCostCenterRefId,
            workLocationTaxBranchRefId: workLocationTaxBranchRefId,
            reason: reason);

        return (currentPrimary, created);
    }

    // ── Cost Center Allocation Aggregate Operations ───────────────────────────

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

        // Reject if any active schedule starts at or after utcFrom within the requested window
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

        // Automatically close any open/containing schedule that began strictly prior to utcFrom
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

    // ── Bitemporal Evaluation Helpers ─────────────────────────────────────────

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

    public PositionAssignment? GetPrimaryPositionAsOf(DateTimeOffset asOfUtc) =>
        _positionAssignments
            .Where(a => a.IsPrimary && a.IsEffectiveAt(asOfUtc))
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefault();

    public CostAllocationSchedule? GetCostAllocationAsOf(DateTimeOffset asOfUtc) =>
        _costAllocationSchedules
            .Where(s => s.IsEffectiveAt(asOfUtc))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault();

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
            // Supersede zero-length slice at exact timestamp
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

        // If terminating, cancel any future status periods scheduled after utcFrom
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

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"WorkRelationship '{ReferenceId}' has already been deleted.");
        }
    }

    private void EnsureNotTerminatedOrCancelled()
    {
        if (CurrentStatus == WorkRelationshipStatus.Terminated.Key ||
            CurrentStatus == WorkRelationshipStatus.CancelledHire.Key)
        {
            throw new InvalidOperationException($"Cannot modify work relationship '{ReferenceId}' while in '{CurrentStatus}' status.");
        }
    }
}
