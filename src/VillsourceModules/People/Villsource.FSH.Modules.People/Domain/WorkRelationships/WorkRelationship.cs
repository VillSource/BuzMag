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

        // OriginalHireDate is intentionally preserved across rehires.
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
