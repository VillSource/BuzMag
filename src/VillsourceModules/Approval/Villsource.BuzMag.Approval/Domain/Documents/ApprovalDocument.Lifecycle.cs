using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Events;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed partial class ApprovalDocument
{
    public void Complete(
        string outcome,
        ApprovalDocumentStatus terminalStatus,
        ApprovalActor actor,
        string? comment,
        JsonDocument? resultPayload,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (IsTerminal)
        {
            return;
        }

        if (!IsTerminalStatus(terminalStatus))
        {
            throw new ArgumentException($"Status '{terminalStatus}' is not a terminal status.", nameof(terminalStatus));
        }

        string normalizedOutcome = DomainText.Required(outcome, ApprovalRules.MaxActionLength);
        string? normalizedComment = DomainText.Optional(comment, ApprovalRules.MaxCommentLength);

        FinalizeDocument(new FinalizationRequest(
            TerminalStatus: terminalStatus,
            LogEventType: ApprovalLogEventType.Completed,
            Outcome: normalizedOutcome,
            Actor: actor,
            Comment: normalizedComment,
            DefaultLogComment: $"Completed with outcome '{normalizedOutcome}'.",
            ResultPayload: DomainJson.CloneOptional(resultPayload),
            NowUtc: nowUtc));
    }

    public void Withdraw(ApprovalActor actor, string? reason, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        EnsureNotTerminal(nameof(Withdraw));

        if (!actor.HasUser)
        {
            throw new ArgumentException("Withdraw actor must have a UserId.", nameof(actor));
        }

        string? normalizedReason = DomainText.Optional(reason, ApprovalRules.MaxCommentLength);

        FinalizeDocument(new FinalizationRequest(
            TerminalStatus: ApprovalDocumentStatus.Withdrawn,
            LogEventType: ApprovalLogEventType.Withdrawn,
            Outcome: ApprovalBuiltInActions.Withdraw,
            Actor: actor,
            Comment: normalizedReason,
            DefaultLogComment: "Document withdrawn by submitter.",
            ResultPayload: null,
            NowUtc: nowUtc));
    }

    public void Cancel(ApprovalActor actor, string? reason, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (IsTerminal)
        {
            return;
        }

        string? normalizedReason = DomainText.Optional(reason, ApprovalRules.MaxCommentLength);

        FinalizeDocument(new FinalizationRequest(
            TerminalStatus: ApprovalDocumentStatus.Cancelled,
            LogEventType: ApprovalLogEventType.Cancelled,
            Outcome: "Cancelled",
            Actor: actor,
            Comment: normalizedReason,
            DefaultLogComment: "Approval cancelled.",
            ResultPayload: null,
            NowUtc: nowUtc));
    }

    public void MarkFaulted(string? reason, DateTimeOffset nowUtc)
    {
        if (IsTerminal)
        {
            return;
        }

        string? normalizedReason = DomainText.Optional(reason, ApprovalRules.MaxCommentLength);

        FinalizeDocument(new FinalizationRequest(
            TerminalStatus: ApprovalDocumentStatus.Faulted,
            LogEventType: ApprovalLogEventType.Faulted,
            Outcome: "Faulted",
            Actor: ApprovalActor.System,
            Comment: normalizedReason,
            DefaultLogComment: "Workflow instance faulted unexpectedly.",
            ResultPayload: null,
            NowUtc: nowUtc));
    }

    public ApprovalLog AppendLog(ApprovalLogEntrySpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return AppendLogInternal(spec);
    }

    public void RequestNotice(string recipientUserId, string title, string message)
    {
        string normalizedRecipient = DomainText.Required(recipientUserId, ApprovalRules.MaxActorIdLength);
        string normalizedTitle = DomainText.Required(title, ApprovalRules.MaxTitleLength);
        string normalizedMessage = DomainText.Required(message, ApprovalRules.MaxCommentLength);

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

    private void FinalizeDocument(FinalizationRequest request)
    {
        CancelOpenStagesAndReviews(request.NowUtc);

        Status = request.TerminalStatus;
        FinalOutcome = request.Outcome;
        FinalActorUserId = request.Actor.UserId;
        FinalActorPersonRefId = request.Actor.PersonRefId;
        FinalComment = request.Comment;
        ResultPayload = request.ResultPayload;
        CompletedAtUtc = request.NowUtc;
        CurrentStageName = null;

        AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: request.LogEventType,
            occurredAtUtc: request.NowUtc,
            action: request.Outcome,
            actor: request.Actor,
            comment: request.Comment ?? request.DefaultLogComment,
            data: request.ResultPayload));

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentCompletedDomainEvent(
                ReferenceId,
                AttemptNo,
                WorkflowInstanceId,
                Source,
                DocumentType,
                DocumentNo,
                SourceDocumentRefId,
                request.Outcome,
                request.TerminalStatus,
                request.Actor.UserId,
                request.Actor.PersonRefId,
                request.Comment,
                request.ResultPayload?.RootElement.GetRawText(),
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    private ApprovalLog AppendLogInternal(ApprovalLogEntrySpec spec)
    {
        int sequenceNo = NextLogSequenceNo++;
        ApprovalLog log = ApprovalLog.Create(Id, sequenceNo, spec);
        _logs.Add(log);
        return log;
    }

    private void CancelOpenStagesAndReviews(DateTimeOffset nowUtc)
    {
        foreach (ApprovalStage stage in _stages)
        {
            if (stage.Status == ApprovalStageStatus.Pending)
            {
                stage.CancelStage(nowUtc);
            }
        }

        foreach (ApprovalReview review in _reviews)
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
            throw new InvalidOperationException(
                $"Cannot execute '{operation}' on approval document '{ReferenceId}' in terminal status '{Status}'.");
        }
    }

    private readonly record struct FinalizationRequest(
        ApprovalDocumentStatus TerminalStatus,
        ApprovalLogEventType LogEventType,
        string Outcome,
        ApprovalActor Actor,
        string? Comment,
        string DefaultLogComment,
        JsonDocument? ResultPayload,
        DateTimeOffset NowUtc);
}
