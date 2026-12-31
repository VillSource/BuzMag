using System.Text.Json;
using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Contracts.Dtos;

public sealed record ApprovalDocumentSummaryDto(
    string DocumentRefId,
    string Source,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId,
    string? SourceUrl,
    int AttemptNo,
    string? Title,
    string AnchorPersonRefId,
    string? AnchorUserId,
    string? AnchorName,
    string? InitiatorPersonRefId,
    string InitiatorUserId,
    string? InitiatorName,
    bool IsOnBehalf,
    ApprovalDocumentStatus Status,
    string? BusinessStatus,
    string? CurrentStageName,
    IReadOnlyList<string> PendingReviewerNames,
    string? FinalOutcome,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record ApprovalInboxItemDto(
    string ReviewRefId,
    string DocumentRefId,
    string StageRefId,
    string Source,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId,
    string? SourceUrl,
    string? Title,
    string StageName,
    string? Instructions,
    ApprovalStageMode StageMode,
    string AnchorPersonRefId,
    string? AnchorName,
    string? InitiatorPersonRefId,
    string? InitiatorName,
    bool IsOnBehalf,
    string ResolvedByRule,
    string? DelegatedFromPersonRefId,
    string? DelegatedFromName,
    ApprovalDocumentStatus Status,
    string? BusinessStatus,
    JsonElement Payload,
    DateTimeOffset AssignedAtUtc,
    DateTimeOffset? DueAtUtc,
    bool IsOverdue);

public sealed record ApprovalInboxCountDto(int TotalPending, int OverdueCount);

public sealed record ApprovalReviewItemDto(
    string ReviewRefId,
    string ReviewerUserId,
    string? ReviewerPersonRefId,
    string? ReviewerName,
    string ResolvedByRule,
    string? DelegatedFromPersonRefId,
    ApprovalReviewStatus Status,
    string? Decision,
    bool IsCustomAction,
    string? Comment,
    JsonElement? ActionInput,
    DateTimeOffset AssignedAtUtc,
    DateTimeOffset? DueAtUtc,
    DateTimeOffset? ReviewedAtUtc);

public sealed record ApprovalStageDetailDto(
    string StageRefId,
    int StageOrder,
    string StageName,
    string? Instructions,
    ApprovalStageMode Mode,
    int RequiredCount,
    bool AllowWithdrawal,
    ApprovalStageStatus Status,
    string? Outcome,
    DateTimeOffset OpenedAtUtc,
    DateTimeOffset? DueAtUtc,
    DateTimeOffset? CompletedAtUtc,
    IReadOnlyList<ApprovalReviewItemDto> Reviews);

public sealed record ApprovalAttemptBriefDto(
    string DocumentRefId,
    int AttemptNo,
    ApprovalDocumentStatus Status,
    string? FinalOutcome,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record ApprovalDocumentDetailDto(
    string DocumentRefId,
    string Source,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId,
    string? SourceUrl,
    int AttemptNo,
    string? Title,
    string AnchorPersonRefId,
    string? AnchorUserId,
    string? AnchorName,
    string? InitiatorPersonRefId,
    string InitiatorUserId,
    string? InitiatorName,
    bool IsOnBehalf,
    ApprovalDocumentStatus Status,
    string? BusinessStatus,
    string? CurrentStageName,
    string? FinalOutcome,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    JsonElement Payload,
    JsonElement? ResultPayload,
    IReadOnlyList<ApprovalStageDetailDto> Stages,
    IReadOnlyList<ApprovalAttemptBriefDto> Attempts);

public sealed record ApprovalLogItemDto(
    long Id,
    int SequenceNo,
    string? StageRefId,
    string? ReviewRefId,
    ApprovalLogEventType EventType,
    string? Action,
    string? ActorUserId,
    string? ActorPersonRefId,
    string? ActorName,
    string? OnBehalfOfPersonRefId,
    string? Comment,
    JsonElement? Data,
    DateTimeOffset OccurredAtUtc);
