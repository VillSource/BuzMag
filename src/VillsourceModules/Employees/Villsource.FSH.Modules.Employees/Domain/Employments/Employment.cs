using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments.Events;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Domain.Employments;

public sealed partial class Employment : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<EmploymentContract> _contracts = [];

    private Employment() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid EmployeeId { get; private set; }
    public Employee? Employee { get; }

    public string PositionRefId { get; private set; } = default!;
    public string PositionCode { get; private set; } = default!;
    public string PositionTitle { get; private set; } = default!;
    public string LegalEntityRefId { get; private set; } = default!;
    public string OrgUnitRefId { get; private set; } = default!;

    public string AssignmentType { get; private set; } = EmploymentAssignmentType.Primary.Key;
    public bool IsPrimary { get; private set; }
    public decimal FtePercentage { get; private set; } = 100m;
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? Reason { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<EmploymentContract> Contracts => _contracts.AsReadOnly();

    public static Employment Create(
        Guid employeeId,
        string employeeRefId,
        string positionRefId,
        string positionCode,
        string positionTitle,
        string legalEntityRefId,
        string orgUnitRefId,
        string assignmentType,
        bool isPrimary,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo = null,
        decimal ftePercentage = 100m,
        string? reason = null)
    {
        if (employeeId == Guid.Empty) throw new ArgumentException("EmployeeId cannot be empty.", nameof(employeeId));
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(orgUnitRefId);

        var resolvedType = EmploymentAssignmentType.FromKey(assignmentType);
        if (resolvedType == EmploymentAssignmentType.Acting && isPrimary)
        {
            throw new InvalidOperationException("An Acting employment cannot be marked as Primary.");
        }

        EmploymentRules.ValidateFte(ftePercentage);
        var (utcFrom, utcTo) = EmploymentRules.NormalizeAndValidateValidity(effectiveFrom, effectiveTo);

        var entity = new Employment
        {
            Id = Guid.CreateVersion7(),
            EmployeeId = employeeId,
            PositionRefId = positionRefId.Trim(),
            PositionCode = positionCode.Trim(),
            PositionTitle = positionTitle.Trim(),
            LegalEntityRefId = legalEntityRefId.Trim(),
            OrgUnitRefId = orgUnitRefId.Trim(),
            AssignmentType = resolvedType.Key,
            IsPrimary = isPrimary,
            FtePercentage = ftePercentage,
            EffectiveFrom = utcFrom,
            EffectiveTo = utcTo,
            Reason = EmployeeRules.NormalizeOptional(reason),
            IsActive = true
        };

        entity.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmploymentAssignedDomainEvent(
                EmploymentId: entity.Id,
                EmploymentRefId: entity.ReferenceId,
                EmployeeId: entity.EmployeeId,
                EmployeeRefId: employeeRefId.Trim(),
                PositionRefId: entity.PositionRefId,
                AssignmentType: entity.AssignmentType,
                IsPrimary: entity.IsPrimary,
                EffectiveFrom: entity.EffectiveFrom,
                EffectiveTo: entity.EffectiveTo,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return entity;
    }

    public bool Update(
        string assignmentType,
        bool isPrimary,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo = null,
        decimal ftePercentage = 100m,
        string? reason = null)
    {
        EnsureNotDeleted();

        var resolvedType = EmploymentAssignmentType.FromKey(assignmentType);
        if (resolvedType == EmploymentAssignmentType.Acting && isPrimary)
        {
            throw new InvalidOperationException("An Acting employment cannot be marked as Primary.");
        }

        EmploymentRules.ValidateFte(ftePercentage);
        var (utcFrom, utcTo) = EmploymentRules.NormalizeAndValidateValidity(effectiveFrom, effectiveTo);
        var normalizedReason = EmployeeRules.NormalizeOptional(reason);

        if (string.Equals(AssignmentType, resolvedType.Key, StringComparison.Ordinal) &&
            IsPrimary == isPrimary &&
            FtePercentage == ftePercentage &&
            EffectiveFrom == utcFrom &&
            EffectiveTo == utcTo &&
            string.Equals(Reason, normalizedReason, StringComparison.Ordinal))
        {
            return false;
        }

        AssignmentType = resolvedType.Key;
        IsPrimary = isPrimary;
        FtePercentage = ftePercentage;
        EffectiveFrom = utcFrom;
        EffectiveTo = utcTo;
        Reason = normalizedReason;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmploymentUpdatedDomainEvent(
                EmploymentId: Id,
                EmploymentRefId: ReferenceId,
                EmployeeId: EmployeeId,
                PositionRefId: PositionRefId,
                AssignmentType: AssignmentType,
                IsPrimary: IsPrimary,
                EffectiveFrom: EffectiveFrom,
                EffectiveTo: EffectiveTo,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return true;
    }

    public void End(DateTimeOffset effectiveTo, string? reason = null)
    {
        EnsureNotDeleted();
        if (!IsActive) return;

        var utcEnd = effectiveTo.ToUniversalTime();
        if (utcEnd < EffectiveFrom)
        {
            utcEnd = EffectiveFrom;
        }

        EffectiveTo = utcEnd;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Reason = reason.Trim();
        }

        IsActive = false;

        var employeeRefId = Employee?.ReferenceId ?? string.Empty;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmploymentEndedDomainEvent(
                EmploymentId: Id,
                EmploymentRefId: ReferenceId,
                EmployeeId: EmployeeId,
                EmployeeRefId: employeeRefId,
                PositionRefId: PositionRefId,
                EffectiveTo: utcEnd,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void PromoteToPrimary()
    {
        EnsureNotDeleted();
        if (!IsActive)
        {
            throw new InvalidOperationException("Cannot promote an inactive employment to Primary.");
        }

        if (AssignmentType == EmploymentAssignmentType.Acting.Key)
        {
            throw new InvalidOperationException("An Acting employment cannot be promoted to Primary.");
        }

        IsPrimary = true;
    }

    public void DemoteFromPrimary()
    {
        EnsureNotDeleted();
        IsPrimary = false;
    }

    public void SyncPositionSnapshot(string positionCode, string positionTitle, string orgUnitRefId)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(positionCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(orgUnitRefId);

        PositionCode = positionCode.Trim();
        PositionTitle = positionTitle.Trim();
        OrgUnitRefId = orgUnitRefId.Trim();
    }

    public bool IsEffectiveAt(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        return !IsDeleted && IsActive && EffectiveFrom <= utc && (!EffectiveTo.HasValue || EffectiveTo.Value >= utc);
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;

        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
        IsDeleted = true;
        IsActive = false;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmploymentDeletedDomainEvent(
                EmploymentId: Id,
                EmploymentRefId: ReferenceId,
                EmployeeId: EmployeeId,
                PositionRefId: PositionRefId,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Employment '{ReferenceId}' has already been deleted.");
        }
    }
}
