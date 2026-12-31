using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Evaluation;
using Villsource.BuzMag.Approval.Domain.Events;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Domain.Documents;

public sealed partial class ApprovalDocument : AggregateRoot<ApprovalDocumentId>, IAuditableEntity, ISoftDeletable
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

    public bool IsTerminal => IsTerminalStatus(Status);

    public static bool IsTerminalStatus(ApprovalDocumentStatus status) =>
        status is ApprovalDocumentStatus.Approved
            or ApprovalDocumentStatus.Rejected
            or ApprovalDocumentStatus.Returned
            or ApprovalDocumentStatus.Withdrawn
            or ApprovalDocumentStatus.Cancelled
            or ApprovalDocumentStatus.Faulted;

    public static ApprovalDocument Submit(SubmitApprovalDocumentSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);

        var document = new ApprovalDocument
        {
            Id = ApprovalDocumentId.NewV7(),
            ReferenceId = VillsourceId.Key,
            Source = spec.Source.Source,
            DocumentType = spec.Source.DocumentType,
            DocumentNo = spec.Source.DocumentNo,
            SourceDocumentRefId = spec.Source.SourceDocumentRefId,
            SourceUrl = spec.Source.SourceUrl,
            AttemptNo = spec.AttemptNo,
            Title = spec.Title,
            AnchorPersonRefId = spec.Anchor.PersonRefId,
            AnchorUserId = spec.Anchor.UserId,
            AnchorName = spec.Anchor.Name,
            InitiatorPersonRefId = spec.Initiator.PersonRefId,
            InitiatorUserId = spec.Initiator.UserId!,
            InitiatorName = spec.Initiator.Name,
            IsOnBehalf = spec.IsOnBehalf,
            Payload = spec.ClonePayload(),
            Status = ApprovalDocumentStatus.Submitted,
            WorkflowDefinitionId = spec.Workflow.DefinitionId,
            WorkflowInstanceId = spec.Workflow.InstanceId,
            SubmittedAtUtc = spec.SubmittedAtUtc,
            NextLogSequenceNo = 1,
        };

        document.AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.Submitted,
            occurredAtUtc: spec.SubmittedAtUtc,
            actor: spec.Initiator,
            onBehalfOfPersonRefId: document.IsOnBehalf ? document.AnchorPersonRefId : null,
            comment: $"Submitted attempt #{document.AttemptNo}."));

        document.RaiseSubmittedEvent();
        return document;
    }

    public ApprovalStage? GetActivePendingStage() =>
        _stages
            .Where(s => s.Status == ApprovalStageStatus.Pending)
            .OrderByDescending(s => s.StageOrder)
            .FirstOrDefault();

    public bool IsSubmitterOrSubject(string userId) =>
        EqualsIgnoreCase(InitiatorUserId, userId) ||
        EqualsIgnoreCase(AnchorUserId, userId);

    public bool IsParticipant(string userId) =>
        IsSubmitterOrSubject(userId) ||
        _reviews.Any(r =>
            EqualsIgnoreCase(r.ReviewerUserId, userId) ||
            EqualsIgnoreCase(r.ActionedByUserId, userId));

    public bool CanWithdraw(string userId)
    {
        if (IsTerminal || !IsSubmitterOrSubject(userId))
        {
            return false;
        }

        ApprovalStage? activeStage = GetActivePendingStage();
        return activeStage is null || activeStage.AllowWithdrawal;
    }

    public ApprovalStage OpenStage(OpenApprovalStageSpec spec, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(spec);
        EnsureNotTerminal(nameof(OpenStage));

        CancelOpenStagesAndReviews(nowUtc);

        ApprovalStage stage = ApprovalStage.Create(
            approvalDocumentId: Id,
            stageOrder: _stages.Count + 1,
            spec: spec,
            openedAtUtc: nowUtc);

        _stages.Add(stage);
        Status = ApprovalDocumentStatus.InReview;
        CurrentStageName = stage.StageName;

        AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.StageOpened,
            occurredAtUtc: nowUtc,
            stageId: stage.Id,
            comment: $"Stage '{stage.StageName}' opened ({stage.Mode})."));

        return stage;
    }

    public ApprovalReview AssignReviewer(
        ApprovalStage stage,
        ReviewerAssignment assignment,
        DateTimeOffset? dueAtUtc,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(assignment);
        EnsureNotTerminal(nameof(AssignReviewer));
        EnsurePendingStageBelongsToDocument(stage, nameof(AssignReviewer));

        ApprovalReview review = ApprovalReview.Create(
            approvalDocumentId: Id,
            approvalStageId: stage.Id,
            assignment: assignment,
            assignedAtUtc: nowUtc,
            dueAtUtc: dueAtUtc);

        _reviews.Add(review);

        AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.ReviewerAssigned,
            occurredAtUtc: nowUtc,
            stageId: stage.Id,
            reviewId: review.Id,
            actor: assignment.Reviewer,
            comment: $"Assigned to {review.ReviewerName} via rule '{review.ResolvedByRule}'."));

        RaiseReviewerAssignedEvent(stage, review);
        return review;
    }

    public ApprovalStage? BindActiveStageActionTrigger(JsonDocument mergedActions, string? bookmarkId = null)
    {
        if (IsTerminal)
        {
            return null;
        }

        ApprovalStage? activeStage = GetActivePendingStage();
        if (activeStage is null)
        {
            return null;
        }

        activeStage.UpdateAllowedActionsAndBookmark(mergedActions, bookmarkId);
        return activeStage;
    }

    public ApprovalStage? EscalateActiveStage(
        IReadOnlyList<ReviewerAssignment> fallbacks,
        string? reason,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(fallbacks);

        if (IsTerminal || fallbacks.Count == 0)
        {
            return null;
        }

        ApprovalStage? activeStage = GetActivePendingStage();
        if (activeStage is null)
        {
            return null;
        }

        foreach (ApprovalReview pendingReview in _reviews.Where(
                     r => r.ApprovalStageId == activeStage.Id && r.Status == ApprovalReviewStatus.Pending))
        {
            pendingReview.MarkReassigned(nowUtc);
        }

        foreach (ReviewerAssignment fallback in fallbacks)
        {
            AssignReviewer(activeStage, fallback, activeStage.DueAtUtc, nowUtc);
        }

        string? normalizedReason = DomainText.Optional(reason, ApprovalRules.MaxCommentLength);
        AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.Escalated,
            occurredAtUtc: nowUtc,
            stageId: activeStage.Id,
            comment: normalizedReason ?? $"Escalated stage '{activeStage.StageName}' to {fallbacks.Count} fallback reviewer(s)."));

        return activeStage;
    }

    public StageEvaluationOutcome RecordReviewDecision(
        ApprovalStage stage,
        ApprovalReview review,
        ReviewDecisionSpec decision,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(review);
        ArgumentNullException.ThrowIfNull(decision);
        EnsureNotTerminal(nameof(RecordReviewDecision));
        EnsurePendingStageBelongsToDocument(stage, nameof(RecordReviewDecision));

        if (review.ApprovalDocumentId != Id || review.ApprovalStageId != stage.Id)
        {
            throw new InvalidOperationException(
                $"Review '{review.ReferenceId}' does not belong to stage '{stage.ReferenceId}' of document '{ReferenceId}'.");
        }

        review.RecordDecision(decision, nowUtc);

        AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.ActionTaken,
            occurredAtUtc: nowUtc,
            stageId: stage.Id,
            reviewId: review.Id,
            action: decision.Decision,
            actor: decision.Actor,
            onBehalfOfPersonRefId: decision.OnBehalfOfPersonRefId,
            comment: decision.Comment,
            data: review.ActionInput));

        StageEvaluationOutcome outcome = StageCompletionEvaluator.Evaluate(
            stage,
            _reviews,
            decision.Decision,
            nowUtc);

        if (outcome.HasWinningOutcome)
        {
            stage.CompleteStage(outcome.WinningOutcome!, nowUtc);
        }

        return outcome;
    }

    public ApprovalLog AddComment(
        ApprovalStageId? stageId,
        ApprovalReviewId? reviewId,
        ApprovalActor actor,
        string comment,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (!actor.HasUser)
        {
            throw new ArgumentException("Comment actor must have a UserId.", nameof(actor));
        }

        string normalizedComment = DomainText.Required(comment, ApprovalRules.MaxCommentLength);

        return AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.Commented,
            occurredAtUtc: nowUtc,
            stageId: stageId,
            reviewId: reviewId,
            actor: actor,
            comment: normalizedComment));
    }

    public void SetBusinessStatus(
        string businessStatus,
        string? stageName,
        ApprovalActor actor,
        string? comment,
        bool notifySource,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);

        string normalizedStatus = DomainText.Required(businessStatus, ApprovalRules.MaxStatusLength);
        string? normalizedStageName = DomainText.Optional(stageName, ApprovalRules.MaxStageNameLength);
        string? normalizedComment = DomainText.Optional(comment, ApprovalRules.MaxCommentLength);

        BusinessStatus = normalizedStatus;
        if (normalizedStageName is not null)
        {
            CurrentStageName = normalizedStageName;
        }

        AppendLogInternal(ApprovalLogEntrySpec.CreateTrusted(
            eventType: ApprovalLogEventType.StatusChanged,
            occurredAtUtc: nowUtc,
            action: normalizedStatus,
            actor: actor,
            comment: normalizedComment ?? $"Business status changed to '{normalizedStatus}'."));

        if (notifySource)
        {
            RaiseStatusChangedEvent(normalizedStatus, actor, normalizedComment);
        }
    }

    private void EnsurePendingStageBelongsToDocument(ApprovalStage stage, string operation)
    {
        if (stage.ApprovalDocumentId != Id)
        {
            throw new InvalidOperationException(
                $"Stage '{stage.ReferenceId}' does not belong to document '{ReferenceId}'.");
        }

        if (stage.Status != ApprovalStageStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Cannot execute '{operation}' on stage '{stage.ReferenceId}' in status '{stage.Status}'.");
        }
    }

    private void RaiseSubmittedEvent()
    {
        AddDomainEvent(DomainEvent.Create((eventId, occurredOnUtc) =>
            new ApprovalDocumentSubmittedDomainEvent(
                Id,
                ReferenceId,
                AttemptNo,
                Source,
                DocumentType,
                DocumentNo,
                SourceDocumentRefId,
                SourceUrl,
                Title,
                AnchorPersonRefId,
                AnchorUserId,
                InitiatorPersonRefId,
                InitiatorUserId,
                IsOnBehalf,
                WorkflowDefinitionId,
                WorkflowInstanceId,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    private void RaiseReviewerAssignedEvent(ApprovalStage stage, ApprovalReview review)
    {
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
    }

    private void RaiseStatusChangedEvent(string normalizedStatus, ApprovalActor actor, string? normalizedComment)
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
                actor.UserId,
                actor.PersonRefId,
                normalizedComment,
                eventId,
                occurredOnUtc,
                CorrelationId: WorkflowInstanceId)));
    }

    private static bool EqualsIgnoreCase(string? left, string right) =>
        !string.IsNullOrWhiteSpace(left) &&
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
