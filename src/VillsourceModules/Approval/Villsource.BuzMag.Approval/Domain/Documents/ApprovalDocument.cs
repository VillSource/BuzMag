using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Domain.Events;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed partial class ApprovalDocument : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<ApprovalStage> _stages = [];
    private readonly List<ApprovalReview> _reviews = [];
    private readonly List<ApprovalLog> _logs = [];

    private ApprovalDocument() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Source { get; private set; } = default!;
    public string DocumentType { get; private set; } = default!;
    public string DocumentNo { get; private set; } = default!;
    public string? SourceDocumentRefId { get; private set; }
    public string? SourceUrl { get; private set; }
    public int AttemptNo { get; private set; }
    public string Title { get; private set; } = default!;

    public string AnchorPersonRefId { get; private set; } = default!;
    public string? AnchorUserId { get; private set; }
    public string? AnchorName { get; private set; }

    public string? InitiatorPersonRefId { get; private set; }
    public string InitiatorUserId { get; private set; } = default!;
    public string? InitiatorName { get; private set; }
    public bool IsOnBehalf { get; private set; }

    public JsonDocument Payload { get; private set; } = default!;
    public ApprovalDocumentStatus Status { get; private set; } = ApprovalDocumentStatus.Submitted;
    public string? BusinessStatus { get; private set; }
    public string? CurrentStageName { get; private set; }

    public string? FinalOutcome { get; private set; }
    public string? FinalActorUserId { get; private set; }
    public string? FinalActorPersonRefId { get; private set; }
    public string? FinalComment { get; private set; }
    public JsonDocument? ResultPayload { get; private set; }

    public string WorkflowDefinitionId { get; private set; } = default!;
    public string WorkflowInstanceId { get; private set; } = default!;
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public int NextLogSequenceNo { get; private set; } = 1;

    public IReadOnlyCollection<ApprovalStage> Stages => _stages.AsReadOnly();
    public IReadOnlyCollection<ApprovalReview> Reviews => _reviews.AsReadOnly();
    public IReadOnlyCollection<ApprovalLog> Logs => _logs.AsReadOnly();

    public bool IsTerminal => Status is ApprovalDocumentStatus.Approved
        or ApprovalDocumentStatus.Rejected
        or ApprovalDocumentStatus.Returned
        or ApprovalDocumentStatus.Withdrawn
        or ApprovalDocumentStatus.Cancelled
        or ApprovalDocumentStatus.Faulted;

    public static ApprovalDocument Submit(
        string source,
        string documentType,
        string documentNo,
        string? sourceDocumentRefId,
        string? sourceUrl,
        int attemptNo,
        string title,
        string anchorPersonRefId,
        string? anchorUserId,
        string? anchorName,
        string? initiatorPersonRefId,
        string initiatorUserId,
        string? initiatorName,
        bool isOnBehalf,
        JsonDocument payload,
        string workflowDefinitionId,
        string workflowInstanceId,
        DateTimeOffset submittedAtUtc)
    {
        if (attemptNo <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptNo), "AttemptNo must be greater than zero.");
        }

        var document = new ApprovalDocument
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Source = ApprovalRules.NormalizeRequired(source, ApprovalRules.MaxSourceLength, nameof(source)),
            DocumentType = ApprovalRules.NormalizeRequired(documentType, ApprovalRules.MaxDocTypeLength, nameof(documentType)),
            DocumentNo = ApprovalRules.NormalizeRequired(documentNo, ApprovalRules.MaxDocNoLength, nameof(documentNo)),
            SourceDocumentRefId = ApprovalRules.NormalizeOptional(sourceDocumentRefId, ApprovalRules.MaxRefIdLength, nameof(sourceDocumentRefId)),
            SourceUrl = ApprovalRules.NormalizeOptional(sourceUrl, ApprovalRules.MaxUrlLength, nameof(sourceUrl)),
            AttemptNo = attemptNo,
            Title = ApprovalRules.NormalizeRequired(title, ApprovalRules.MaxTitleLength, nameof(title)),
            AnchorPersonRefId = ApprovalRules.NormalizeRequired(anchorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(anchorPersonRefId)),
            AnchorUserId = ApprovalRules.NormalizeOptional(anchorUserId, ApprovalRules.MaxActorIdLength, nameof(anchorUserId)),
            AnchorName = ApprovalRules.NormalizeOptional(anchorName, ApprovalRules.MaxActorNameLength, nameof(anchorName)),
            InitiatorPersonRefId = ApprovalRules.NormalizeOptional(initiatorPersonRefId, ApprovalRules.MaxRefIdLength, nameof(initiatorPersonRefId)),
            InitiatorUserId = ApprovalRules.NormalizeRequired(initiatorUserId, ApprovalRules.MaxActorIdLength, nameof(initiatorUserId)),
            InitiatorName = ApprovalRules.NormalizeOptional(initiatorName, ApprovalRules.MaxActorNameLength, nameof(initiatorName)),
            IsOnBehalf = isOnBehalf,
            Payload = ApprovalRules.CloneJsonDocument(payload, nameof(payload)),
            Status = ApprovalDocumentStatus.Submitted,
            WorkflowDefinitionId = ApprovalRules.NormalizeRequired(workflowDefinitionId, ApprovalRules.MaxWorkflowIdLength, nameof(workflowDefinitionId)),
            WorkflowInstanceId = ApprovalRules.NormalizeRequired(workflowInstanceId, ApprovalRules.MaxWorkflowIdLength, nameof(workflowInstanceId)),
            SubmittedAtUtc = submittedAtUtc,
            NextLogSequenceNo = 1,
        };

        document.AppendLogInternal(
            eventType: ApprovalLogEventType.Submitted,
            occurredAtUtc: submittedAtUtc,
            actorUserId: document.InitiatorUserId,
            actorPersonRefId: document.InitiatorPersonRefId,
            actorName: document.InitiatorName,
            onBehalfOfPersonRefId: document.IsOnBehalf ? document.AnchorPersonRefId : null,
            comment: $"Submitted attempt #{document.AttemptNo}.");

        document.AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentSubmittedDomainEvent(
                document.Id,
                document.ReferenceId,
                document.AttemptNo,
                document.Source,
                document.DocumentType,
                document.DocumentNo,
                document.SourceDocumentRefId,
                document.SourceUrl,
                document.Title,
                document.AnchorPersonRefId,
                document.AnchorUserId,
                document.InitiatorPersonRefId,
                document.InitiatorUserId,
                document.IsOnBehalf,
                document.WorkflowDefinitionId,
                document.WorkflowInstanceId,
                eventId,
                occurredOnUtc,
                CorrelationId: document.WorkflowInstanceId)));

        return document;
    }

    public ApprovalStage OpenStage(
        string stageName,
        string? instructions,
        ApprovalStageMode mode,
        int requiredCount,
        decimal? requiredPercent,
        JsonDocument? shortCircuitActions,
        JsonDocument? allowedActions,
        bool allowWithdrawal,
        string? bookmarkId,
        DateTimeOffset nowUtc,
        DateTimeOffset? dueAtUtc = null)
    {
        EnsureNotTerminal(nameof(OpenStage));

        var stage = ApprovalStage.Create(
            approvalDocumentId: Id,
            stageOrder: _stages.Count + 1,
            stageName: stageName,
            instructions: instructions,
            mode: mode,
            requiredCount: requiredCount,
            requiredPercent: requiredPercent,
            shortCircuitActions: shortCircuitActions,
            allowedActions: allowedActions,
            allowWithdrawal: allowWithdrawal,
            bookmarkId: bookmarkId,
            openedAtUtc: nowUtc,
            dueAtUtc: dueAtUtc);

        _stages.Add(stage);
        Status = ApprovalDocumentStatus.InReview;
        CurrentStageName = stage.StageName;

        AppendLogInternal(
            eventType: ApprovalLogEventType.StageOpened,
            occurredAtUtc: nowUtc,
            approvalStageId: stage.Id,
            comment: $"Stage '{stage.StageName}' opened ({stage.Mode}).");

        return stage;
    }

    public ApprovalReview AssignReviewer(
        ApprovalStage stage,
        ApproverTargetDto target,
        DateTimeOffset? dueAtUtc,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(target);
        EnsureNotTerminal(nameof(AssignReviewer));

        if (stage.ApprovalDocumentId != Id)
        {
            throw new InvalidOperationException($"Stage '{stage.ReferenceId}' does not belong to document '{ReferenceId}'.");
        }

        if (stage.Status != ApprovalStageStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot assign reviewer to stage '{stage.ReferenceId}' in status '{stage.Status}'.");
        }

        var review = ApprovalReview.Create(
            approvalDocumentId: Id,
            approvalStageId: stage.Id,
            target: target,
            assignedAtUtc: nowUtc,
            dueAtUtc: dueAtUtc);

        _reviews.Add(review);

        AppendLogInternal(
            eventType: ApprovalLogEventType.ReviewerAssigned,
            occurredAtUtc: nowUtc,
            approvalStageId: stage.Id,
            approvalReviewId: review.Id,
            actorUserId: review.ReviewerUserId,
            actorPersonRefId: review.ReviewerPersonRefId,
            actorName: review.ReviewerName,
            comment: $"Assigned to {review.ReviewerName} via rule '{review.ResolvedByRule}'.");

        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalReviewerAssignedDomainEvent(
                ReferenceId,
                stage.ReferenceId,
                review.ReferenceId,
                WorkflowInstanceId,
                Source,
                DocumentType,
                DocumentNo,
                review.ReviewerUserId,
                Title,
                $"Approval required for {DocumentNo} ({stage.StageName})",
                SourceUrl,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));

        return review;
    }

    public ApprovalLog AddComment(
        Guid? stageId,
        Guid? reviewId,
        string actorUserId,
        string? actorPersonRefId,
        string? actorName,
        string comment,
        DateTimeOffset nowUtc)
    {
        string normalizedActorUserId = ApprovalRules.NormalizeRequired(actorUserId, ApprovalRules.MaxActorIdLength, nameof(actorUserId));
        string normalizedComment = ApprovalRules.NormalizeRequired(comment, ApprovalRules.MaxCommentLength, nameof(comment));

        return AppendLogInternal(
            eventType: ApprovalLogEventType.Commented,
            occurredAtUtc: nowUtc,
            approvalStageId: stageId,
            approvalReviewId: reviewId,
            actorUserId: normalizedActorUserId,
            actorPersonRefId: actorPersonRefId,
            actorName: actorName,
            comment: normalizedComment);
    }

    public void SetBusinessStatus(
        string businessStatus,
        string? stageName,
        string? actorUserId,
        string? actorPersonRefId,
        string? comment,
        bool notifySource,
        DateTimeOffset nowUtc)
    {
        string normalizedStatus = ApprovalRules.NormalizeRequired(businessStatus, ApprovalRules.MaxStatusLength, nameof(businessStatus));
        string? normalizedStageName = ApprovalRules.NormalizeOptional(stageName, ApprovalRules.MaxStageNameLength, nameof(stageName));

        BusinessStatus = normalizedStatus;
        if (normalizedStageName is not null)
        {
            CurrentStageName = normalizedStageName;
        }

        AppendLogInternal(
            eventType: ApprovalLogEventType.StatusChanged,
            occurredAtUtc: nowUtc,
            action: normalizedStatus,
            actorUserId: actorUserId,
            actorPersonRefId: actorPersonRefId,
            comment: comment ?? $"Business status changed to '{normalizedStatus}'.");

        if (notifySource)
        {
            AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
                new ApprovalStatusChangedDomainEvent(
                    ReferenceId,
                    AttemptNo,
                    WorkflowInstanceId,
                    Source,
                    DocumentType,
                    DocumentNo,
                    SourceDocumentRefId,
                    CurrentStageName,
                    normalizedStatus,
                    actorUserId,
                    actorPersonRefId,
                    comment,
                    eventId,
                    occurredOnUtc,
                    CorrelationId: WorkflowInstanceId)));
        }
    }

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
