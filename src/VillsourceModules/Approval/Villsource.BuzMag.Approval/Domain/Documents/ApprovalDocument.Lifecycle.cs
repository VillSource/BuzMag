using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Events;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed partial class ApprovalDocument
{
    public void Complete(
        string outcome,
        ApprovalDocumentStatus terminalStatus,
        string? actorUserId,
        string? actorPersonRefId,
        string? comment,
        JsonDocument? resultPayload,
        DateTimeOffset nowUtc)
    {
        if (IsTerminal)
        {
            return;
        }

        if (terminalStatus is ApprovalDocumentStatus.Submitted or ApprovalDocumentStatus.InReview)
        {
            throw new ArgumentException($"Status '{terminalStatus}' is not a terminal status.", nameof(terminalStatus));
        }

        string normalizedOutcome = ApprovalRules.NormalizeRequired(outcome, ApprovalRules.MaxActionLength, nameof(outcome));
        string? normalizedActorUserId = ApprovalRules.NormalizeOptional(actorUserId, ApprovalRules.MaxActorIdLength, nameof(actorUserId));
        string? normalizedActorPersonRefId = ApprovalRules.NormalizeOptional(actorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(actorPersonRefId));
        string? normalizedComment = ApprovalRules.NormalizeOptional(comment, ApprovalRules.MaxCommentLength, nameof(comment));
        JsonDocument? clonedResult = ApprovalRules.CloneOptionalJsonDocument(resultPayload);

        CancelOpenStagesAndReviews(nowUtc);

        Status = terminalStatus;
        FinalOutcome = normalizedOutcome;
        FinalActorUserId = normalizedActorUserId;
        FinalActorPersonRefId = normalizedActorPersonRefId;
        FinalComment = normalizedComment;
        ResultPayload = clonedResult;
        CompletedAtUtc = nowUtc;
        CurrentStageName = null;

        AppendLogInternal(
            eventType: ApprovalLogEventType.Completed,
            occurredAtUtc: nowUtc,
            action: normalizedOutcome,
            actorUserId: normalizedActorUserId,
            actorPersonRefId: normalizedActorPersonRefId,
            comment: normalizedComment ?? $"Completed with outcome '{normalizedOutcome}'.",
            data: clonedResult);

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentCompletedDomainEvent(
                ReferenceId,
                AttemptNo,
                WorkflowInstanceId,
                Source,
                DocumentType,
                DocumentNo,
                SourceDocumentRefId,
                normalizedOutcome,
                terminalStatus,
                normalizedActorUserId,
                normalizedActorPersonRefId,
                normalizedComment,
                clonedResult?.RootElement.GetRawText(),
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    public void Withdraw(
        string actorUserId,
        string? actorPersonRefId,
        string? actorName,
        string? reason,
        DateTimeOffset nowUtc)
    {
        EnsureNotTerminal(nameof(Withdraw));

        string normalizedActorUserId = ApprovalRules.NormalizeRequired(actorUserId, ApprovalRules.MaxActorIdLength, nameof(actorUserId));
        string? normalizedActorPersonRefId = ApprovalRules.NormalizeOptional(actorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(actorPersonRefId));
        string? normalizedActorName = ApprovalRules.NormalizeOptional(actorName, ApprovalRules.MaxActorNameLength, nameof(actorName));
        string? normalizedReason = ApprovalRules.NormalizeOptional(reason, ApprovalRules.MaxCommentLength, nameof(reason));

        CancelOpenStagesAndReviews(nowUtc);

        Status = ApprovalDocumentStatus.Withdrawn;
        FinalOutcome = ApprovalBuiltInActions.Withdraw;
        FinalActorUserId = normalizedActorUserId;
        FinalActorPersonRefId = normalizedActorPersonRefId;
        FinalComment = normalizedReason;
        CompletedAtUtc = nowUtc;
        CurrentStageName = null;

        AppendLogInternal(
            eventType: ApprovalLogEventType.Withdrawn,
            occurredAtUtc: nowUtc,
            action: ApprovalBuiltInActions.Withdraw,
            actorUserId: normalizedActorUserId,
            actorPersonRefId: normalizedActorPersonRefId,
            actorName: normalizedActorName,
            comment: normalizedReason ?? "Document withdrawn by submitter.");

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentCompletedDomainEvent(
                ReferenceId,
                AttemptNo,
                WorkflowInstanceId,
                Source,
                DocumentType,
                DocumentNo,
                SourceDocumentRefId,
                FinalOutcome,
                ApprovalDocumentStatus.Withdrawn,
                normalizedActorUserId,
                normalizedActorPersonRefId,
                normalizedReason,
                ResultPayloadJson: null,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    public void Cancel(
        string? actorUserId,
        string? actorPersonRefId,
        string? actorName,
        string? reason,
        DateTimeOffset nowUtc)
    {
        if (IsTerminal)
        {
            return;
        }

        string? normalizedActorUserId = ApprovalRules.NormalizeOptional(actorUserId, ApprovalRules.MaxActorIdLength, nameof(actorUserId));
        string? normalizedActorPersonRefId = ApprovalRules.NormalizeOptional(actorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(actorPersonRefId));
        string? normalizedActorName = ApprovalRules.NormalizeOptional(actorName, ApprovalRules.MaxActorNameLength, nameof(actorName));
        string? normalizedReason = ApprovalRules.NormalizeOptional(reason, ApprovalRules.MaxCommentLength, nameof(reason));

        CancelOpenStagesAndReviews(nowUtc);

        Status = ApprovalDocumentStatus.Cancelled;
        FinalOutcome = "Cancelled";
        FinalActorUserId = normalizedActorUserId;
        FinalActorPersonRefId = normalizedActorPersonRefId;
        FinalComment = normalizedReason;
        CompletedAtUtc = nowUtc;
        CurrentStageName = null;

        AppendLogInternal(
            eventType: ApprovalLogEventType.Cancelled,
            occurredAtUtc: nowUtc,
            action: "Cancelled",
            actorUserId: normalizedActorUserId,
            actorPersonRefId: normalizedActorPersonRefId,
            actorName: normalizedActorName,
            comment: normalizedReason ?? "Approval cancelled.");

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentCompletedDomainEvent(
                ReferenceId,
                AttemptNo,
                WorkflowInstanceId,
                Source,
                DocumentType,
                DocumentNo,
                SourceDocumentRefId,
                FinalOutcome,
                ApprovalDocumentStatus.Cancelled,
                normalizedActorUserId,
                normalizedActorPersonRefId,
                normalizedReason,
                ResultPayloadJson: null,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    public void MarkFaulted(string? reason, DateTimeOffset nowUtc)
    {
        if (IsTerminal)
        {
            return;
        }

        string? normalizedReason = ApprovalRules.NormalizeOptional(reason, ApprovalRules.MaxCommentLength, nameof(reason));

        CancelOpenStagesAndReviews(nowUtc);

        Status = ApprovalDocumentStatus.Faulted;
        FinalOutcome = "Faulted";
        FinalComment = normalizedReason;
        CompletedAtUtc = nowUtc;
        CurrentStageName = null;

        AppendLogInternal(
            eventType: ApprovalLogEventType.Faulted,
            occurredAtUtc: nowUtc,
            action: "Faulted",
            comment: normalizedReason ?? "Workflow instance faulted unexpectedly.");

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentCompletedDomainEvent(
                ReferenceId,
                AttemptNo,
                WorkflowInstanceId,
                Source,
                DocumentType,
                DocumentNo,
                SourceDocumentRefId,
                FinalOutcome,
                ApprovalDocumentStatus.Faulted,
                FinalActorUserId: null,
                FinalActorPersonRefId: null,
                normalizedReason,
                ResultPayloadJson: null,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    public ApprovalLog AppendLog(
        ApprovalLogEventType eventType,
        DateTimeOffset nowUtc,
        Guid? stageId = null,
        Guid? reviewId = null,
        string? action = null,
        string? actorUserId = null,
        string? actorPersonRefId = null,
        string? actorName = null,
        string? onBehalfOfPersonRefId = null,
        string? comment = null,
        JsonDocument? data = null) =>
        AppendLogInternal(
            eventType,
            nowUtc,
            stageId,
            reviewId,
            action,
            actorUserId,
            actorPersonRefId,
            actorName,
            onBehalfOfPersonRefId,
            comment,
            data);

    public void RequestNotice(string recipientUserId, string title, string message)
    {
        string normalizedRecipient = ApprovalRules.NormalizeRequired(recipientUserId, ApprovalRules.MaxActorIdLength, nameof(recipientUserId));
        string normalizedTitle = ApprovalRules.NormalizeRequired(title, ApprovalRules.MaxTitleLength, nameof(title));
        string normalizedMessage = ApprovalRules.NormalizeRequired(message, ApprovalRules.MaxCommentLength, nameof(message));

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalNoticeRequestedDomainEvent(
                ReferenceId,
                normalizedRecipient,
                normalizedTitle,
                normalizedMessage,
                SourceUrl,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    private ApprovalLog AppendLogInternal(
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
        int sequenceNo = NextLogSequenceNo++;
        var log = ApprovalLog.Create(
            approvalDocumentId: Id,
            sequenceNo: sequenceNo,
            eventType: eventType,
            occurredAtUtc: occurredAtUtc,
            approvalStageId: approvalStageId,
            approvalReviewId: approvalReviewId,
            action: action,
            actorUserId: actorUserId,
            actorPersonRefId: actorPersonRefId,
            actorName: actorName,
            onBehalfOfPersonRefId: onBehalfOfPersonRefId,
            comment: comment,
            data: data);

        _logs.Add(log);
        return log;
    }

    private void CancelOpenStagesAndReviews(DateTimeOffset nowUtc)
    {
        foreach (var stage in _stages)
        {
            if (stage.Status == ApprovalStageStatus.Pending)
            {
                stage.CancelStage(nowUtc);
            }
        }

        foreach (var review in _reviews)
        {
            if (review.Status == ApprovalReviewStatus.Pending)
            {
                review.MarkCancelled(nowUtc);
            }
        }
    }

    private void EnsureNotTerminal(string operation)
    {
        if (IsTerminal)
        {
            throw new InvalidOperationException($"Cannot execute '{operation}' on approval document '{ReferenceId}' in terminal status '{Status}'.");
        }
    }
}
