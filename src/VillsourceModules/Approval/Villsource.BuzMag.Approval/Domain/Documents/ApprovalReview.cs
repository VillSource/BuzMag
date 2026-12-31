using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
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
        ReviewerAssignment assignment,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset? dueAtUtc = null,
        string? bookmarkIdOverride = null)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        if (approvalDocumentId == Guid.Empty)
        {
            throw new ArgumentException("ApprovalDocumentId is required.", nameof(approvalDocumentId));
        }

        if (approvalStageId == Guid.Empty)
        {
            throw new ArgumentException("ApprovalStageId is required.", nameof(approvalStageId));
        }

        return new ApprovalReview
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            ApprovalDocumentId = approvalDocumentId,
            ApprovalStageId = approvalStageId,
            ReviewerUserId = assignment.Reviewer.UserId!,
            ReviewerPersonRefId = assignment.Reviewer.PersonRefId,
            ReviewerName = assignment.Reviewer.Name!,
            ResolvedByRule = assignment.ResolvedByRule,
            DelegatedFromPersonRefId = assignment.DelegatedFromPersonRefId,
            DelegatedFromName = assignment.DelegatedFromName,
            Status = ApprovalReviewStatus.Pending,
            BookmarkIdOverride = DomainText.Optional(bookmarkIdOverride, ApprovalRules.MaxWorkflowIdLength),
            AssignedAtUtc = assignedAtUtc,
            DueAtUtc = dueAtUtc,
        };
    }

    internal void RecordDecision(ReviewDecisionSpec spec, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(spec);

        if (Status != ApprovalReviewStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot record decision on review '{ReferenceId}' in status '{Status}'.");
        }

        Decision = spec.Decision;
        IsCustomAction = spec.IsCustomAction;
        Comment = spec.Comment;
        ActionInput = spec.CloneActionInput();
        ActionedByUserId = spec.Actor.UserId!;
        ActionedByPersonRefId = spec.Actor.PersonRefId;
        Status = ApprovalReviewStatus.Reviewed;
        ReviewedAtUtc = nowUtc;
    }

    // Legacy overload removed in Phase 4 once ApprovalDecisionService migrates to ApprovalDocument.RecordReviewDecision.
    public void RecordDecision(
        string decision,
        bool isCustom,
        string? comment,
        JsonDocument? actionInput,
        string actorUserId,
        string? actorPersonRefId,
        DateTimeOffset nowUtc) =>
        RecordDecision(
            ReviewDecisionSpec.Create(
                decision,
                isCustom,
                ApprovalActor.RequiredUser(actorUserId, actorPersonRefId),
                comment,
                actionInput),
            nowUtc);

    public void SetBookmarkIdOverride(string? bookmarkIdOverride)
    {
        BookmarkIdOverride = DomainText.Optional(bookmarkIdOverride, ApprovalRules.MaxWorkflowIdLength);
    }

    public void MarkSuperseded(DateTimeOffset nowUtc) =>
        TransitionPendingTo(ApprovalReviewStatus.Superseded, nowUtc);

    public void MarkReassigned(DateTimeOffset nowUtc) =>
        TransitionPendingTo(ApprovalReviewStatus.Reassigned, nowUtc);

    public void MarkExpired(DateTimeOffset nowUtc) =>
        TransitionPendingTo(ApprovalReviewStatus.Expired, nowUtc);

    public void MarkCancelled(DateTimeOffset nowUtc) =>
        TransitionPendingTo(ApprovalReviewStatus.Cancelled, nowUtc);

    private void TransitionPendingTo(ApprovalReviewStatus targetStatus, DateTimeOffset nowUtc)
    {
        if (Status != ApprovalReviewStatus.Pending)
        {
            return;
        }

        Status = targetStatus;
        ReviewedAtUtc = nowUtc;
    }
}
