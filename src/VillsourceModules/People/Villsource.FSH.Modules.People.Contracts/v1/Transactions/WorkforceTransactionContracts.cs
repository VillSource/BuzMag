using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.FSH.Modules.People.Contracts.v1.Transactions;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public sealed record WorkforceTransactionSummaryDto(
    string ReferenceId,
    string PersonRefId,
    string? WorkRelationshipRefId,
    string? LegalEntityRefId,
    string ActionType,
    string LifecycleState,
    string? ReasonCode,
    string Summary,
    DateTimeOffset EffectiveDateUtc,
    DateTimeOffset RecordedOnUtc,
    string SourceChannel,
    string? SourceDocumentRef,
    string? InitiatedByUserId,
    string? ApprovedByUserId,
    string? CorrectionOfTransactionRefId);

public sealed record WorkforceTransactionDetailDto(
    string ReferenceId,
    string PersonRefId,
    string? WorkRelationshipRefId,
    string? LegalEntityRefId,
    string ActionType,
    string LifecycleState,
    string? ReasonCode,
    string Summary,
    string? Notes,
    DateTimeOffset EffectiveDateUtc,
    DateTimeOffset RecordedOnUtc,
    string SourceChannel,
    string? SourceDocumentRef,
    string? InitiatedByUserId,
    string? ApprovedByUserId,
    string? CorrectionOfTransactionRefId,
    string? BeforeSnapshotJson,
    string? AfterSnapshotJson);

// ── Commands ──────────────────────────────────────────────────────────────────

public sealed record CancelScheduledTransactionCommand(
    string TransactionRefId,
    string? Reason = null) : IRequest<string>;

// ── Queries ───────────────────────────────────────────────────────────────────

public sealed record GetWorkforceTransactionByRefIdQuery(
    string TransactionRefId) : IRequest<WorkforceTransactionDetailDto>;

public sealed record GetPersonTimelineQuery(
    string PersonRefId,
    string? WorkRelationshipRefId = null) : IRequest<IReadOnlyList<WorkforceTransactionSummaryDto>>;

public sealed record SearchWorkforceTransactionsQuery : IPagedQuery, IRequest<PagedResponse<WorkforceTransactionSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? PersonRefId { get; set; }
    public string? WorkRelationshipRefId { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? ActionType { get; set; }
    public string? LifecycleState { get; set; }
    public DateTimeOffset? EffectiveFromUtc { get; set; }
    public DateTimeOffset? EffectiveToUtc { get; set; }
}
