using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed class ApprovalStage : BaseEntity<ApprovalStageId>
{
    private ApprovalStage() { }

    public ApprovalStageRefId ReferenceId { get; private set; }
    public ApprovalDocumentId ApprovalDocumentId { get; private set; }
    public int StageOrder { get; private set; }
    public string StageName { get; private set; } = default!;
    public string? Instructions { get; private set; }
    public ApprovalStageMode Mode { get; private set; }
    public int RequiredCount { get; private set; }
    public decimal? RequiredPercent { get; private set; }
    public JsonDocument ShortCircuitActions { get; private set; } = default!;
    public JsonDocument AllowedActions { get; private set; } = default!;
    public bool AllowWithdrawal { get; private set; }
    public ApprovalStageStatus Status { get; private set; } = ApprovalStageStatus.Pending;
    public string? Outcome { get; private set; }
    public string? BookmarkId { get; private set; }
    public DateTimeOffset OpenedAtUtc { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public StageQuorum ToQuorum() => StageQuorum.Create(Mode, RequiredCount, RequiredPercent);

    internal static ApprovalStage Create(
        ApprovalDocumentId approvalDocumentId,
        int stageOrder,
        OpenApprovalStageSpec spec,
        DateTimeOffset openedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (!approvalDocumentId.IsInitialized())
        {
            throw new ArgumentException("ApprovalDocumentId is required.", nameof(approvalDocumentId));
        }

        if (stageOrder <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stageOrder), "StageOrder must be greater than zero.");
        }

        return new ApprovalStage
        {
            Id = ApprovalStageId.NewV7(),
            ReferenceId = ApprovalStageRefId.Next(),
            ApprovalDocumentId = approvalDocumentId,
            StageOrder = stageOrder,
            StageName = spec.StageName,
            Instructions = spec.Instructions,
            Mode = spec.Quorum.Mode,
            RequiredCount = spec.Quorum.RequiredCount,
            RequiredPercent = spec.Quorum.RequiredPercent,
            ShortCircuitActions = spec.CloneShortCircuitActions(),
            AllowedActions = spec.CloneAllowedActions(),
            AllowWithdrawal = spec.AllowWithdrawal,
            Status = ApprovalStageStatus.Pending,
            BookmarkId = spec.BookmarkId,
            OpenedAtUtc = openedAtUtc,
            DueAtUtc = spec.DueAtUtc,
        };
    }

    internal void UpdateAllowedActionsAndBookmark(JsonDocument mergedActions, string? bookmarkId)
    {
        if (Status != ApprovalStageStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot update actions on stage '{ReferenceId}' in status '{Status}'.");
        }

        AllowedActions = DomainJson.CloneArrayOrEmpty(mergedActions);

        string? normalizedBookmarkId = DomainText.Optional(bookmarkId, ApprovalRules.MaxWorkflowIdLength);
        if (normalizedBookmarkId is not null)
        {
            BookmarkId = normalizedBookmarkId;
        }
    }

    internal void CompleteStage(string outcome, DateTimeOffset nowUtc)
    {
        string normalizedOutcome = DomainText.Required(outcome, ApprovalRules.MaxActionLength);
        TransitionPendingTo(ApprovalStageStatus.Completed, nowUtc, normalizedOutcome);
    }

    internal void CancelStage(DateTimeOffset nowUtc) =>
        TransitionPendingTo(ApprovalStageStatus.Cancelled, nowUtc);

    internal void MarkExpired(DateTimeOffset nowUtc) =>
        TransitionPendingTo(ApprovalStageStatus.Expired, nowUtc);

    private void TransitionPendingTo(
        ApprovalStageStatus targetStatus,
        DateTimeOffset nowUtc,
        string? outcome = null)
    {
        if (Status != ApprovalStageStatus.Pending)
        {
            return;
        }

        Status = targetStatus;
        if (outcome is not null)
        {
            Outcome = outcome;
        }

        CompletedAtUtc = nowUtc;
    }
}
