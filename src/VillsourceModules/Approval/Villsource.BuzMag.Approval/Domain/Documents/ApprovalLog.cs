using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Specs;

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

    internal static ApprovalLog Create(Guid approvalDocumentId, int sequenceNo, ApprovalLogEntrySpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);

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
            ApprovalStageId = spec.StageId,
            ApprovalReviewId = spec.ReviewId,
            SequenceNo = sequenceNo,
            EventType = spec.EventType,
            Action = spec.Action,
            ActorUserId = spec.Actor.UserId,
            ActorPersonRefId = spec.Actor.PersonRefId,
            ActorName = spec.Actor.Name,
            OnBehalfOfPersonRefId = spec.OnBehalfOfPersonRefId,
            Comment = spec.Comment,
            Data = spec.CloneData(),
            OccurredAtUtc = spec.OccurredAtUtc,
        };
    }
}
