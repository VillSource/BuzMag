using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed class ApprovalLog : BaseEntity<Guid>
{
    private ApprovalLog() { }

    public Guid ApprovalDocumentId { get; private set; }
    public Guid? ApprovalStageId { get; private set; }
    public Guid? ApprovalReviewId { get; private set; }
    public int SequenceNo { get; private set; }
    public ApprovalLogEventType EventType { get; private set; }
    public string? Action { get; private set; }
    public string? ActorUserId { get; private set; }
    public string? ActorPersonRefId { get; private set; }
    public string? ActorName { get; private set; }
    public string? OnBehalfOfPersonRefId { get; private set; }
    public string? Comment { get; private set; }
    public JsonDocument? Data { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    internal static ApprovalLog Create(
        Guid approvalDocumentId,
        int sequenceNo,
        ApprovalLogEventType eventType,
        DateTimeOffset occurredAtUtc,
        Guid? approvalStageId = null,
        Guid? approvalReviewId = null,
        string? action = null,
        string? actorUserId = null,
        string? actorPersonRefId = null,
        string? actorName = null,
        string? onBehalfOfPersonRefId = null,
        string? comment = null,
        JsonDocument? data = null)
    {
        if (approvalDocumentId == Guid.Empty)
        {
            throw new ArgumentException("ApprovalDocumentId is required.", nameof(approvalDocumentId));
        }

        if (sequenceNo <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sequenceNo), "SequenceNo must be greater than zero.");
        }

        return new ApprovalLog
        {
            Id = Guid.CreateVersion7(),
            ApprovalDocumentId = approvalDocumentId,
            ApprovalStageId = approvalStageId,
            ApprovalReviewId = approvalReviewId,
            SequenceNo = sequenceNo,
            EventType = eventType,
            Action = ApprovalRules.NormalizeOptional(action, ApprovalRules.MaxActionLength, nameof(action)),
            ActorUserId = ApprovalRules.NormalizeOptional(actorUserId, ApprovalRules.MaxActorIdLength, nameof(actorUserId)),
            ActorPersonRefId = ApprovalRules.NormalizeOptional(actorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(actorPersonRefId)),
            ActorName = ApprovalRules.NormalizeOptional(actorName, ApprovalRules.MaxActorNameLength, nameof(actorName)),
            OnBehalfOfPersonRefId = ApprovalRules.NormalizeOptional(onBehalfOfPersonRefId, ApprovalRules.MaxRefIdLength, nameof(onBehalfOfPersonRefId)),
            Comment = ApprovalRules.NormalizeOptional(comment, ApprovalRules.MaxCommentLength, nameof(comment)),
            Data = ApprovalRules.CloneOptionalJsonDocument(data),
            OccurredAtUtc = occurredAtUtc,
        };
    }
}
