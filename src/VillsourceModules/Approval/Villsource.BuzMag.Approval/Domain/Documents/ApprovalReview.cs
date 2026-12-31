using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed class ApprovalReview : BaseEntity<Guid>
{
    private ApprovalReview() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid ApprovalDocumentId { get; private set; }
    public Guid ApprovalStageId { get; private set; }
    public string ReviewerUserId { get; private set; } = default!;
    public string? ReviewerPersonRefId { get; private set; }
    public string ReviewerName { get; private set; } = default!;
    public string ResolvedByRule { get; private set; } = default!;
    public string? DelegatedFromPersonRefId { get; private set; }
    public string? DelegatedFromName { get; private set; }
    public ApprovalReviewStatus Status { get; private set; } = ApprovalReviewStatus.Pending;
    public string? Decision { get; private set; }
    public bool IsCustomAction { get; private set; }
    public string? Comment { get; private set; }
    public JsonDocument? ActionInput { get; private set; }
    public string? ActionedByUserId { get; private set; }
    public string? ActionedByPersonRefId { get; private set; }
    public string? BookmarkIdOverride { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }

    internal static ApprovalReview Create(
        Guid approvalDocumentId,
        Guid approvalStageId,
        ApproverTargetDto target,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset? dueAtUtc = null,
        string? bookmarkIdOverride = null)
    {
        if (approvalDocumentId == Guid.Empty)
        {
            throw new ArgumentException("ApprovalDocumentId is required.", nameof(approvalDocumentId));
        }

        if (approvalStageId == Guid.Empty)
        {
            throw new ArgumentException("ApprovalStageId is required.", nameof(approvalStageId));
        }

        ArgumentNullException.ThrowIfNull(target);

        return new ApprovalReview
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            ApprovalDocumentId = approvalDocumentId,
            ApprovalStageId = approvalStageId,
            ReviewerUserId = ApprovalRules.NormalizeRequired(target.UserId, ApprovalRules.MaxActorIdLength, nameof(target.UserId)),
            ReviewerPersonRefId = ApprovalRules.NormalizeOptional(target.PersonRefId, ApprovalRules.MaxRefIdLength, nameof(target.PersonRefId)),
            ReviewerName = ApprovalRules.NormalizeRequired(target.DisplayName, ApprovalRules.MaxActorNameLength, nameof(target.DisplayName)),
            ResolvedByRule = ApprovalRules.NormalizeRequired(target.ResolvedByRule, ApprovalRules.MaxResolvedByRuleLength, nameof(target.ResolvedByRule)),
            DelegatedFromPersonRefId = ApprovalRules.NormalizeOptional(target.DelegatedFromPersonRefId, ApprovalRules.MaxRefIdLength, nameof(target.DelegatedFromPersonRefId)),
            DelegatedFromName = ApprovalRules.NormalizeOptional(target.DelegatedFromName, ApprovalRules.MaxActorNameLength, nameof(target.DelegatedFromName)),
            Status = ApprovalReviewStatus.Pending,
            BookmarkIdOverride = ApprovalRules.NormalizeOptional(bookmarkIdOverride, ApprovalRules.MaxWorkflowIdLength, nameof(bookmarkIdOverride)),
            AssignedAtUtc = assignedAtUtc,
            DueAtUtc = dueAtUtc,
        };
    }

    public void RecordDecision(
        string decision,
        bool isCustom,
        string? comment,
        JsonDocument? actionInput,
        string actorUserId,
        string? actorPersonRefId,
        DateTimeOffset nowUtc)
    {
        if (Status != ApprovalReviewStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot record decision on review '{ReferenceId}' in status '{Status}'.");
        }

        Decision = ApprovalRules.NormalizeRequired(decision, ApprovalRules.MaxActionLength, nameof(decision));
        IsCustomAction = isCustom;
        Comment = ApprovalRules.NormalizeOptional(comment, ApprovalRules.MaxCommentLength, nameof(comment));
        ActionInput = ApprovalRules.CloneOptionalJsonDocument(actionInput);
        ActionedByUserId = ApprovalRules.NormalizeRequired(actorUserId, ApprovalRules.MaxActorIdLength, nameof(actorUserId));
        ActionedByPersonRefId = ApprovalRules.NormalizeOptional(actorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(actorPersonRefId));
        Status = ApprovalReviewStatus.Reviewed;
        ReviewedAtUtc = nowUtc;
    }

    public void SetBookmarkIdOverride(string? bookmarkIdOverride)
    {
        BookmarkIdOverride = ApprovalRules.NormalizeOptional(bookmarkIdOverride, ApprovalRules.MaxWorkflowIdLength, nameof(bookmarkIdOverride));
    }

    public void MarkSuperseded(DateTimeOffset nowUtc)
    {
        if (Status != ApprovalReviewStatus.Pending)
        {
            return;
        }

        Status = ApprovalReviewStatus.Superseded;
        ReviewedAtUtc = nowUtc;
    }

    public void MarkReassigned(DateTimeOffset nowUtc)
    {
        if (Status != ApprovalReviewStatus.Pending)
        {
            return;
        }

        Status = ApprovalReviewStatus.Reassigned;
        ReviewedAtUtc = nowUtc;
    }

    public void MarkExpired(DateTimeOffset nowUtc)
    {
        if (Status != ApprovalReviewStatus.Pending)
        {
            return;
        }

        Status = ApprovalReviewStatus.Expired;
        ReviewedAtUtc = nowUtc;
    }

    public void MarkCancelled(DateTimeOffset nowUtc)
    {
        if (Status != ApprovalReviewStatus.Pending)
        {
            return;
        }

        Status = ApprovalReviewStatus.Cancelled;
        ReviewedAtUtc = nowUtc;
    }
}
