using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Identifiers;

namespace Villsource.BuzMag.Approval.Domain.Events;

public sealed record ApprovalDocumentSubmittedDomainEvent(
    ApprovalDocumentId DocumentId,
    ApprovalDocumentRefId DocumentRefId,
    int AttemptNo,
    string Source,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId,
    string? SourceUrl,
    string Title,
    string AnchorPersonRefId,
    string? AnchorUserId,
    string? InitiatorPersonRefId,
    string InitiatorUserId,
    bool IsOnBehalf,
    string WorkflowDefinitionId,
    string WorkflowInstanceId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string? CorrelationId = null,
    string? TenantId = null) : DomainEvent(EventId, OccurredOnUtc, CorrelationId, TenantId);

public sealed record ApprovalReviewerAssignedDomainEvent(
    ApprovalDocumentRefId DocumentRefId,
    ApprovalStageRefId StageRefId,
    ApprovalReviewRefId ReviewRefId,
    string WorkflowInstanceId,
    string DocumentSource,
    string DocumentType,
    string DocumentNo,
    string ReviewerUserId,
    string Title,
    string Message,
    string? SourceUrl,
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string? CorrelationId = null,
    string? TenantId = null) : DomainEvent(EventId, OccurredOnUtc, CorrelationId, TenantId);

public sealed record ApprovalStatusChangedDomainEvent(
    ApprovalDocumentRefId DocumentRefId,
    int AttemptNo,
    string WorkflowInstanceId,
    string DocumentSource,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId,
    string? StageName,
    string BusinessStatus,
    string? ActorUserId,
    string? ActorPersonRefId,
    string? Comment,
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string? CorrelationId = null,
    string? TenantId = null) : DomainEvent(EventId, OccurredOnUtc, CorrelationId, TenantId);

public sealed record ApprovalDocumentCompletedDomainEvent(
    ApprovalDocumentRefId DocumentRefId,
    int AttemptNo,
    string WorkflowInstanceId,
    string DocumentSource,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId,
    string FinalOutcome,
    ApprovalDocumentStatus FinalStatus,
    string? FinalActorUserId,
    string? FinalActorPersonRefId,
    string? FinalComment,
    string? ResultPayloadJson,
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string? CorrelationId = null,
    string? TenantId = null) : DomainEvent(EventId, OccurredOnUtc, CorrelationId, TenantId);

public sealed record ApprovalNoticeRequestedDomainEvent(
    ApprovalDocumentRefId DocumentRefId,
    string RecipientUserId,
    string Title,
    string Message,
    string? SourceUrl,
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string? CorrelationId = null,
    string? TenantId = null) : DomainEvent(EventId, OccurredOnUtc, CorrelationId, TenantId);
