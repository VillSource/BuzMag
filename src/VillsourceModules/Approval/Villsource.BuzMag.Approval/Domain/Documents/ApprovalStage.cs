using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed class ApprovalStage : BaseEntity<Guid>
{
    private ApprovalStage() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid ApprovalDocumentId { get; private set; }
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

    internal static ApprovalStage Create(
        Guid approvalDocumentId,
        int stageOrder,
        string stageName,
        string? instructions,
        ApprovalStageMode mode,
        int requiredCount,
        decimal? requiredPercent,
        JsonDocument? shortCircuitActions,
        JsonDocument? allowedActions,
        bool allowWithdrawal,
        string? bookmarkId,
        DateTimeOffset openedAtUtc,
        DateTimeOffset? dueAtUtc = null)
    {
        if (approvalDocumentId == Guid.Empty)
        {
            throw new ArgumentException("ApprovalDocumentId is required.", nameof(approvalDocumentId));
        }

        if (stageOrder <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stageOrder), "StageOrder must be greater than zero.");
        }

        if (requiredCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredCount), "RequiredCount cannot be negative.");
        }

        if (requiredPercent is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredPercent), "RequiredPercent must be between 0 and 100.");
        }

        return new ApprovalStage
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            ApprovalDocumentId = approvalDocumentId,
            StageOrder = stageOrder,
            StageName = ApprovalRules.NormalizeRequired(stageName, ApprovalRules.MaxStageNameLength, nameof(stageName)),
            Instructions = ApprovalRules.NormalizeOptional(instructions, ApprovalRules.MaxInstructionsLength, nameof(instructions)),
            Mode = mode,
            RequiredCount = requiredCount,
            RequiredPercent = requiredPercent,
            ShortCircuitActions = ApprovalRules.CloneJsonArrayOrEmpty(shortCircuitActions),
            AllowedActions = ApprovalRules.CloneJsonArrayOrEmpty(allowedActions),
            AllowWithdrawal = allowWithdrawal,
            Status = ApprovalStageStatus.Pending,
            BookmarkId = ApprovalRules.NormalizeOptional(bookmarkId, ApprovalRules.MaxWorkflowIdLength, nameof(bookmarkId)),
            OpenedAtUtc = openedAtUtc,
            DueAtUtc = dueAtUtc,
        };
    }

    public void UpdateAllowedActionsAndBookmark(JsonDocument mergedActions, string? bookmarkId)
    {
        if (Status != ApprovalStageStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot update actions on stage '{ReferenceId}' in status '{Status}'.");
        }

        AllowedActions = ApprovalRules.CloneJsonArrayOrEmpty(mergedActions);

        if (!string.IsNullOrWhiteSpace(bookmarkId))
        {
            BookmarkId = ApprovalRules.NormalizeRequired(bookmarkId, ApprovalRules.MaxWorkflowIdLength, nameof(bookmarkId));
        }
    }

    public void CompleteStage(string outcome, DateTimeOffset nowUtc)
    {
        if (Status != ApprovalStageStatus.Pending)
        {
            return;
        }

        Status = ApprovalStageStatus.Completed;
        Outcome = ApprovalRules.NormalizeRequired(outcome, ApprovalRules.MaxActionLength, nameof(outcome));
        CompletedAtUtc = nowUtc;
    }

    public void CancelStage(DateTimeOffset nowUtc)
    {
        if (Status != ApprovalStageStatus.Pending)
        {
            return;
        }

        Status = ApprovalStageStatus.Cancelled;
        CompletedAtUtc = nowUtc;
    }

    public void MarkExpired(DateTimeOffset nowUtc)
    {
        if (Status != ApprovalStageStatus.Pending)
        {
            return;
        }

        Status = ApprovalStageStatus.Expired;
        CompletedAtUtc = nowUtc;
    }
}
