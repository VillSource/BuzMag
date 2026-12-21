using System.Text.Json;
using System.Text.Json.Serialization;
using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.Transactions;

public static class WorkforceTransactionRules
{
    public const int MaxReasonCodeLength = 100;
    public const int MaxSummaryLength = 300;
    public const int MaxNotesLength = 1000;
    public const int MaxSourceDocumentRefLength = 150;

    private static readonly JsonSerializerOptions SnapshotJsonOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string? SerializeSnapshot<T>(T? snapshot) =>
        snapshot is null ? null : JsonSerializer.Serialize(snapshot, SnapshotJsonOptions);
}

/// <summary>
/// Append-only bitemporal Workforce Transaction ledger entry.
/// Intentionally does NOT implement ISoftDeletable: historical ledger records are immutable;
/// only LifecycleState transitions (SCHEDULED -> APPLIED / CANCELLED / SUPERSEDED) are permitted.
/// </summary>
public sealed partial class WorkforceTransaction : BaseEntity<Guid>, IAuditableEntity
{
    private WorkforceTransaction() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public string PersonRefId { get; private set; } = default!;

    public Guid? WorkRelationshipId { get; private set; }
    public string? WorkRelationshipRefId { get; private set; }
    public string? LegalEntityRefId { get; private set; }

    public string ActionType { get; private set; } = default!;
    public string LifecycleState { get; private set; } = TransactionLifecycleState.Applied.Key;
    public string? ReasonCode { get; private set; }
    public string Summary { get; private set; } = default!;
    public string? Notes { get; private set; }

    public DateTimeOffset EffectiveDateUtc { get; private set; }
    public DateTimeOffset RecordedOnUtc { get; private set; }

    public string SourceChannel { get; private set; } = TransactionSourceChannel.Api.Key;
    public string? SourceDocumentRef { get; private set; }
    public string? InitiatedByUserId { get; private set; }
    public string? ApprovedByUserId { get; private set; }

    public Guid? CorrectionOfTransactionId { get; private set; }
    public string? CorrectionOfTransactionRefId { get; private set; }

    public string? BeforeSnapshotJson { get; private set; }
    public string? AfterSnapshotJson { get; private set; }

    public static WorkforceTransaction Record(
        Guid personId,
        string personRefId,
        WorkforceActionType actionType,
        string summary,
        DateTimeOffset effectiveDateUtc,
        Guid? workRelationshipId = null,
        string? workRelationshipRefId = null,
        string? legalEntityRefId = null,
        string? reasonCode = null,
        string? notes = null,
        string? sourceChannel = null,
        string? sourceDocumentRef = null,
        string? initiatedByUserId = null,
        string? approvedByUserId = null,
        Guid? correctionOfTransactionId = null,
        string? correctionOfTransactionRefId = null,
        object? beforeSnapshot = null,
        object? afterSnapshot = null,
        DateTimeOffset? recordedClockUtc = null)
    {
        if (personId == Guid.Empty) throw new ArgumentException("PersonId cannot be empty.", nameof(personId));
        ArgumentException.ThrowIfNullOrWhiteSpace(personRefId);
        ArgumentNullException.ThrowIfNull(actionType);

        var normSummary = PersonRules.NormalizeRequiredText(summary, nameof(summary), WorkforceTransactionRules.MaxSummaryLength);
        var resolvedChannel = string.IsNullOrWhiteSpace(sourceChannel)
            ? TransactionSourceChannel.Api
            : TransactionSourceChannel.FromKey(sourceChannel);

        var nowUtc = (recordedClockUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var utcEffective = effectiveDateUtc.ToUniversalTime();

        var initialState = utcEffective > nowUtc
            ? TransactionLifecycleState.Scheduled
            : TransactionLifecycleState.Applied;

        return new WorkforceTransaction
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            PersonRefId = personRefId.Trim(),
            WorkRelationshipId = workRelationshipId,
            WorkRelationshipRefId = PersonRules.NormalizeOptionalText(workRelationshipRefId, VillsourceId.KeySizes),
            LegalEntityRefId = PersonRules.NormalizeOptionalText(legalEntityRefId, VillsourceId.KeySizes),
            ActionType = actionType.Key,
            LifecycleState = initialState.Key,
            ReasonCode = PersonRules.NormalizeOptionalText(reasonCode, WorkforceTransactionRules.MaxReasonCodeLength, nameof(reasonCode)),
            Summary = normSummary,
            Notes = PersonRules.NormalizeOptionalText(notes, WorkforceTransactionRules.MaxNotesLength, nameof(notes)),
            EffectiveDateUtc = utcEffective,
            RecordedOnUtc = nowUtc,
            SourceChannel = resolvedChannel.Key,
            SourceDocumentRef = PersonRules.NormalizeOptionalText(sourceDocumentRef, WorkforceTransactionRules.MaxSourceDocumentRefLength, nameof(sourceDocumentRef)),
            InitiatedByUserId = PersonRules.NormalizeOptionalText(initiatedByUserId, PersonRules.MaxUserIdLength),
            ApprovedByUserId = PersonRules.NormalizeOptionalText(approvedByUserId, PersonRules.MaxUserIdLength),
            CorrectionOfTransactionId = correctionOfTransactionId,
            CorrectionOfTransactionRefId = PersonRules.NormalizeOptionalText(correctionOfTransactionRefId, VillsourceId.KeySizes),
            BeforeSnapshotJson = WorkforceTransactionRules.SerializeSnapshot(beforeSnapshot),
            AfterSnapshotJson = WorkforceTransactionRules.SerializeSnapshot(afterSnapshot)
        };
    }

    public bool MarkApplied()
    {
        if (LifecycleState != TransactionLifecycleState.Scheduled.Key)
        {
            return false;
        }

        LifecycleState = TransactionLifecycleState.Applied.Key;
        return true;
    }

    public void MarkCancelled()
    {
        if (LifecycleState != TransactionLifecycleState.Scheduled.Key)
        {
            throw new InvalidOperationException($"Only SCHEDULED transactions can be cancelled (current state: '{LifecycleState}').");
        }

        LifecycleState = TransactionLifecycleState.Cancelled.Key;
    }

    public void MarkSuperseded()
    {
        if (LifecycleState == TransactionLifecycleState.Cancelled.Key)
        {
            return;
        }

        LifecycleState = TransactionLifecycleState.Superseded.Key;
    }
}
