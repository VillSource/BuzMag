using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.PositionAssignments;

public static class PositionAssignmentRules
{
    public const int MaxCodeLength = 64;
    public const int MaxTitleLength = 200;
    public const int MaxReasonLength = 500;
    public const decimal MinFte = 0.01m;
    public const decimal MaxSingleSeatFte = 100.00m;
    public const decimal MaxCombinedWorkerFte = 200.00m;

    public static void ValidateFte(decimal ftePercentage)
    {
        if (ftePercentage < MinFte || ftePercentage > MaxSingleSeatFte)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ftePercentage),
                $"FtePercentage must be between {MinFte} and {MaxSingleSeatFte}.");
        }
    }

    public static (DateTimeOffset UtcFrom, DateTimeOffset? UtcTo) NormalizeAndValidateWindow(
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo)
    {
        var from = effectiveFrom.ToUniversalTime();
        var to = effectiveTo?.ToUniversalTime();

        if (to.HasValue && to.Value <= from)
        {
            throw new ArgumentException("EffectiveTo must be strictly after EffectiveFrom.", nameof(effectiveTo));
        }

        return (from, to);
    }

    public static bool WindowsOverlap(
        DateTimeOffset aFrom,
        DateTimeOffset? aTo,
        DateTimeOffset bFrom,
        DateTimeOffset? bTo) =>
        (!aTo.HasValue || bFrom < aTo.Value) && (!bTo.HasValue || aFrom < bTo.Value);
}

public sealed record WorkerPositionAssignedDomainEvent(
    Guid PositionAssignmentId,
    string PositionAssignmentRefId,
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record WorkerPositionEndedDomainEvent(
    Guid PositionAssignmentId,
    string PositionAssignmentRefId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string PositionRefId,
    DateTimeOffset EffectiveToUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed partial class PositionAssignment : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private PositionAssignment() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid WorkRelationshipId { get; private set; }
    public Guid PersonId { get; private set; }

    public string LegalEntityRefId { get; private set; } = default!;
    public string OrgUnitRefId { get; private set; } = default!;
    public string PositionRefId { get; private set; } = default!;
    public string PositionCode { get; private set; } = default!;
    public string PositionTitle { get; private set; } = default!;
    public string? DefaultCostCenterRefId { get; private set; }
    public string? WorkLocationTaxBranchRefId { get; private set; }

    public string AssignmentType { get; private set; } = PositionAssignmentType.Primary.Key;
    public bool IsPrimary { get; private set; }
    public bool ConsumesHeadcount { get; private set; } = true;
    public decimal FtePercentage { get; private set; } = 100m;

    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? Reason { get; private set; }
    public Guid? SourceTransactionId { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static PositionAssignment Create(
        Guid workRelationshipId,
        string workRelationshipRefId,
        Guid personId,
        string personRefId,
        string legalEntityRefId,
        string orgUnitRefId,
        string positionRefId,
        string positionCode,
        string positionTitle,
        string assignmentType,
        bool isPrimary,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo = null,
        decimal ftePercentage = 100m,
        string? defaultCostCenterRefId = null,
        string? workLocationTaxBranchRefId = null,
        string? reason = null,
        Guid? sourceTransactionId = null)
    {
        if (workRelationshipId == Guid.Empty) throw new ArgumentException("WorkRelationshipId cannot be empty.", nameof(workRelationshipId));
        if (personId == Guid.Empty) throw new ArgumentException("PersonId cannot be empty.", nameof(personId));
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(personRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(orgUnitRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(positionTitle);

        var resolvedType = PositionAssignmentType.FromKey(assignmentType);
        if (resolvedType == PositionAssignmentType.Acting && isPrimary)
        {
            throw new InvalidOperationException("An ACTING position assignment cannot be marked as Primary.");
        }

        if (resolvedType == PositionAssignmentType.Primary && !isPrimary)
        {
            isPrimary = true;
        }

        PositionAssignmentRules.ValidateFte(ftePercentage);
        var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(effectiveFrom, effectiveTo);

        var entity = new PositionAssignment
        {
            Id = Guid.CreateVersion7(),
            WorkRelationshipId = workRelationshipId,
            PersonId = personId,
            LegalEntityRefId = legalEntityRefId.Trim(),
            OrgUnitRefId = orgUnitRefId.Trim(),
            PositionRefId = positionRefId.Trim(),
            PositionCode = PersonRules.NormalizeRequiredText(positionCode, nameof(positionCode), PositionAssignmentRules.MaxCodeLength),
            PositionTitle = PersonRules.NormalizeRequiredText(positionTitle, nameof(positionTitle), PositionAssignmentRules.MaxTitleLength),
            DefaultCostCenterRefId = PersonRules.NormalizeOptionalText(defaultCostCenterRefId, VillsourceId.KeySizes, nameof(defaultCostCenterRefId)),
            WorkLocationTaxBranchRefId = PersonRules.NormalizeOptionalText(workLocationTaxBranchRefId, VillsourceId.KeySizes, nameof(workLocationTaxBranchRefId)),
            AssignmentType = resolvedType.Key,
            IsPrimary = isPrimary,
            ConsumesHeadcount = resolvedType.ConsumesHeadcountByDefault,
            FtePercentage = ftePercentage,
            EffectiveFrom = utcFrom,
            EffectiveTo = utcTo,
            Reason = PersonRules.NormalizeOptionalText(reason, PositionAssignmentRules.MaxReasonLength, nameof(reason)),
            SourceTransactionId = sourceTransactionId,
            IsActive = true
        };

        entity.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerPositionAssignedDomainEvent(
                PositionAssignmentId: entity.Id,
                PositionAssignmentRefId: entity.ReferenceId,
                WorkRelationshipId: entity.WorkRelationshipId,
                WorkRelationshipRefId: workRelationshipRefId.Trim(),
                PersonRefId: personRefId.Trim(),
                LegalEntityRefId: entity.LegalEntityRefId,
                PositionRefId: entity.PositionRefId,
                AssignmentType: entity.AssignmentType,
                IsPrimary: entity.IsPrimary,
                EffectiveFromUtc: entity.EffectiveFrom,
                EffectiveToUtc: entity.EffectiveTo,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return entity;
    }

    public bool UpdateTerms(
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo,
        decimal ftePercentage,
        string? workLocationTaxBranchRefId,
        string? reason,
        Guid? sourceTransactionId = null)
    {
        EnsureNotDeleted();
        PositionAssignmentRules.ValidateFte(ftePercentage);
        var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(effectiveFrom, effectiveTo);
        var normBranch = PersonRules.NormalizeOptionalText(workLocationTaxBranchRefId, VillsourceId.KeySizes, nameof(workLocationTaxBranchRefId));
        var normReason = PersonRules.NormalizeOptionalText(reason, PositionAssignmentRules.MaxReasonLength, nameof(reason));

        if (EffectiveFrom == utcFrom &&
            EffectiveTo == utcTo &&
            FtePercentage == ftePercentage &&
            string.Equals(WorkLocationTaxBranchRefId, normBranch, StringComparison.Ordinal) &&
            string.Equals(Reason, normReason, StringComparison.Ordinal))
        {
            return false;
        }

        EffectiveFrom = utcFrom;
        EffectiveTo = utcTo;
        FtePercentage = ftePercentage;
        WorkLocationTaxBranchRefId = normBranch;
        Reason = normReason;
        if (sourceTransactionId.HasValue)
        {
            SourceTransactionId = sourceTransactionId;
        }

        return true;
    }

    public void End(
        DateTimeOffset effectiveToUtc,
        string workRelationshipRefId,
        string personRefId,
        string? reason = null,
        Guid? sourceTransactionId = null)
    {
        EnsureNotDeleted();
        var utcEnd = effectiveToUtc.ToUniversalTime();

        if (utcEnd <= EffectiveFrom)
        {
            // Ending on or before the future start cancels/deactivates this slice immediately
            EffectiveTo = EffectiveFrom;
            IsActive = false;
        }
        else
        {
            EffectiveTo = utcEnd;
            if (utcEnd <= DateTimeOffset.UtcNow)
            {
                IsActive = false;
            }
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            Reason = PersonRules.NormalizeOptionalText(reason, PositionAssignmentRules.MaxReasonLength, nameof(reason));
        }

        if (sourceTransactionId.HasValue)
        {
            SourceTransactionId = sourceTransactionId;
        }

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new WorkerPositionEndedDomainEvent(
                PositionAssignmentId: Id,
                PositionAssignmentRefId: ReferenceId,
                WorkRelationshipRefId: workRelationshipRefId,
                PersonRefId: personRefId,
                PositionRefId: PositionRefId,
                EffectiveToUtc: EffectiveTo!.Value,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void SyncPositionSnapshot(
        string positionCode,
        string positionTitle,
        string orgUnitRefId,
        string? defaultCostCenterRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orgUnitRefId);
        if (IsDeleted) return;

        PositionCode = PersonRules.NormalizeRequiredText(positionCode, nameof(positionCode), PositionAssignmentRules.MaxCodeLength);
        PositionTitle = PersonRules.NormalizeRequiredText(positionTitle, nameof(positionTitle), PositionAssignmentRules.MaxTitleLength);
        OrgUnitRefId = orgUnitRefId.Trim();
        DefaultCostCenterRefId = PersonRules.NormalizeOptionalText(defaultCostCenterRefId, VillsourceId.KeySizes, nameof(defaultCostCenterRefId));
    }

    internal void AttachTransaction(Guid transactionId) => SourceTransactionId = transactionId;

    internal void CancelScheduled()
    {
        if (IsDeleted) return;
        IsDeleted = true;
        IsActive = false;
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

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Position assignment '{ReferenceId}' has already been deleted.");
        }
    }
}
