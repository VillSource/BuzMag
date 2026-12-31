using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;

namespace Villsource.BuzMag.Approval.Services.Internal;

internal static class ApprovalDocumentMapper
{
    public static ApprovalDocumentDetailDto ToDetailDto(
        ApprovalDocument document,
        IReadOnlyList<ApprovalAttemptBriefDto> attempts)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(attempts);

        Dictionary<ApprovalStageId, List<ApprovalReview>> reviewsByStage = document.Reviews
            .GroupBy(r => r.ApprovalStageId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(r => r.AssignedAtUtc).ToList());

        List<ApprovalStageDetailDto> stages = document.Stages
            .OrderBy(s => s.StageOrder)
            .Select(stage =>
            {
                List<ApprovalReviewItemDto> stageReviews = reviewsByStage.TryGetValue(stage.Id, out List<ApprovalReview>? list)
                    ? list.Select(ToReviewItemDto).ToList()
                    : [];

                return new ApprovalStageDetailDto(
                    StageRefId: stage.ReferenceId.Value,
                    StageOrder: stage.StageOrder,
                    StageName: stage.StageName,
                    Instructions: stage.Instructions,
                    Mode: stage.Mode,
                    RequiredCount: stage.RequiredCount,
                    AllowWithdrawal: stage.AllowWithdrawal,
                    Status: stage.Status,
                    Outcome: stage.Outcome,
                    OpenedAtUtc: stage.OpenedAtUtc,
                    DueAtUtc: stage.DueAtUtc,
                    CompletedAtUtc: stage.CompletedAtUtc,
                    Reviews: stageReviews);
            })
            .ToList();

        return new ApprovalDocumentDetailDto(
            DocumentRefId: document.ReferenceId.Value,
            Source: document.Source,
            DocumentType: document.DocumentType,
            DocumentNo: document.DocumentNo,
            SourceDocumentRefId: document.SourceDocumentRefId,
            SourceUrl: document.SourceUrl,
            AttemptNo: document.AttemptNo,
            Title: document.Title,
            AnchorPersonRefId: document.AnchorPersonRefId,
            AnchorUserId: document.AnchorUserId,
            AnchorName: document.AnchorName,
            InitiatorPersonRefId: document.InitiatorPersonRefId,
            InitiatorUserId: document.InitiatorUserId,
            InitiatorName: document.InitiatorName,
            IsOnBehalf: document.IsOnBehalf,
            Status: document.Status,
            BusinessStatus: document.BusinessStatus,
            CurrentStageName: document.CurrentStageName,
            FinalOutcome: document.FinalOutcome,
            SubmittedAtUtc: document.SubmittedAtUtc,
            CompletedAtUtc: document.CompletedAtUtc,
            Payload: document.Payload.RootElement.Clone(),
            ResultPayload: document.ResultPayload?.RootElement.Clone(),
            Stages: stages,
            Attempts: attempts);
    }

    public static ApprovalReviewItemDto ToReviewItemDto(ApprovalReview review)
    {
        ArgumentNullException.ThrowIfNull(review);

        return new ApprovalReviewItemDto(
            ReviewRefId: review.ReferenceId.Value,
            ReviewerUserId: review.ReviewerUserId,
            ReviewerPersonRefId: review.ReviewerPersonRefId,
            ReviewerName: review.ReviewerName,
            ResolvedByRule: review.ResolvedByRule,
            DelegatedFromPersonRefId: review.DelegatedFromPersonRefId,
            Status: review.Status,
            Decision: review.Decision,
            IsCustomAction: review.IsCustomAction,
            Comment: review.Comment,
            ActionInput: review.ActionInput?.RootElement.Clone(),
            AssignedAtUtc: review.AssignedAtUtc,
            DueAtUtc: review.DueAtUtc,
            ReviewedAtUtc: review.ReviewedAtUtc);
    }

    public static ApprovalLogItemDto ToLogItemDto(
        ApprovalLog log,
        ApprovalStageRefId? stageRefId,
        ApprovalReviewRefId? reviewRefId)
    {
        ArgumentNullException.ThrowIfNull(log);

        return new ApprovalLogItemDto(
            Id: log.SequenceNo,
            SequenceNo: log.SequenceNo,
            StageRefId: stageRefId?.Value,
            ReviewRefId: reviewRefId?.Value,
            EventType: log.EventType,
            Action: log.Action,
            ActorUserId: log.ActorUserId,
            ActorPersonRefId: log.ActorPersonRefId,
            ActorName: log.ActorName,
            OnBehalfOfPersonRefId: log.OnBehalfOfPersonRefId,
            Comment: log.Comment,
            Data: log.Data?.RootElement.Clone(),
            OccurredAtUtc: log.OccurredAtUtc);
    }
}
