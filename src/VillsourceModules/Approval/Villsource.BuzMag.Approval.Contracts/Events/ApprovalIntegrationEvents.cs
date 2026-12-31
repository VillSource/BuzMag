using FSH.Framework.Eventing.Abstractions;
using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Contracts.Events;

public sealed record ApprovalReviewerAssignedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string DocumentRefId,
    string StageRefId,
    string ReviewRefId,
    string WorkflowInstanceId,
    string DocumentSource,
    string DocumentType,
    string DocumentNo,
    string ReviewerUserId,
    string Title,
    string Message,
    string? SourceUrl) : IIntegrationEvent;

public sealed record ApprovalStatusChangedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string DocumentRefId,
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
    string? Comment) : IIntegrationEvent;

public sealed record ApprovalCompletedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string DocumentRefId,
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
    string? ResultPayloadJson) : IIntegrationEvent;

public sealed record ApprovalNoticeRequestedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string DocumentRefId,
    string RecipientUserId,
    string Title,
    string Message,
    string? SourceUrl) : IIntegrationEvent;
