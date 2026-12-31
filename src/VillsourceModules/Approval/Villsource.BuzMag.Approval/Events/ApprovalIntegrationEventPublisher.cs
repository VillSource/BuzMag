using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Outbox;
using FSH.Framework.Shared.Multitenancy;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Events;
using Villsource.BuzMag.Approval.Domain.Events;

namespace Villsource.BuzMag.Approval.Events;

public sealed partial class ApprovalIntegrationEventPublisher(
    IOutboxStore outboxStore,
    IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
    ILogger<ApprovalIntegrationEventPublisher> logger) :
    INotificationHandler<ApprovalReviewerAssignedDomainEvent>,
    INotificationHandler<ApprovalStatusChangedDomainEvent>,
    INotificationHandler<ApprovalDocumentCompletedDomainEvent>,
    INotificationHandler<ApprovalNoticeRequestedDomainEvent>
{
    private const string EventSource = "Villsource.BuzMag.Approval";

    public async ValueTask Handle(
        ApprovalReviewerAssignedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        string? tenantId = ResolveTenantId(notification.TenantId);
        string correlationId = notification.CorrelationId ?? notification.EventId.ToString();

        var integrationEvent = new ApprovalReviewerAssignedIntegrationEvent(
            Id: notification.EventId,
            OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
            TenantId: tenantId,
            CorrelationId: correlationId,
            Source: EventSource,
            DocumentRefId: notification.DocumentRefId.Value,
            StageRefId: notification.StageRefId.Value,
            ReviewRefId: notification.ReviewRefId.Value,
            WorkflowInstanceId: notification.WorkflowInstanceId,
            DocumentSource: notification.DocumentSource,
            DocumentType: notification.DocumentType,
            DocumentNo: notification.DocumentNo,
            ReviewerUserId: notification.ReviewerUserId,
            Title: notification.Title,
            Message: notification.Message,
            SourceUrl: notification.SourceUrl);

        LogEnqueuingEvent(nameof(ApprovalReviewerAssignedIntegrationEvent), notification.DocumentRefId.Value, tenantId);
        await outboxStore.AddAsync(integrationEvent, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(
        ApprovalStatusChangedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        string? tenantId = ResolveTenantId(notification.TenantId);
        string correlationId = notification.CorrelationId ?? notification.EventId.ToString();

        var integrationEvent = new ApprovalStatusChangedIntegrationEvent(
            Id: notification.EventId,
            OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
            TenantId: tenantId,
            CorrelationId: correlationId,
            Source: EventSource,
            DocumentRefId: notification.DocumentRefId.Value,
            AttemptNo: notification.AttemptNo,
            WorkflowInstanceId: notification.WorkflowInstanceId,
            DocumentSource: notification.DocumentSource,
            DocumentType: notification.DocumentType,
            DocumentNo: notification.DocumentNo,
            SourceDocumentRefId: notification.SourceDocumentRefId,
            StageName: notification.StageName,
            BusinessStatus: notification.BusinessStatus,
            ActorUserId: notification.ActorUserId,
            ActorPersonRefId: notification.ActorPersonRefId,
            Comment: notification.Comment);

        LogEnqueuingEvent(nameof(ApprovalStatusChangedIntegrationEvent), notification.DocumentRefId.Value, tenantId);
        await outboxStore.AddAsync(integrationEvent, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(
        ApprovalDocumentCompletedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        string? tenantId = ResolveTenantId(notification.TenantId);
        string correlationId = notification.CorrelationId ?? notification.EventId.ToString();

        var integrationEvent = new ApprovalCompletedIntegrationEvent(
            Id: notification.EventId,
            OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
            TenantId: tenantId,
            CorrelationId: correlationId,
            Source: EventSource,
            DocumentRefId: notification.DocumentRefId.Value,
            AttemptNo: notification.AttemptNo,
            WorkflowInstanceId: notification.WorkflowInstanceId,
            DocumentSource: notification.DocumentSource,
            DocumentType: notification.DocumentType,
            DocumentNo: notification.DocumentNo,
            SourceDocumentRefId: notification.SourceDocumentRefId,
            FinalOutcome: notification.FinalOutcome,
            FinalStatus: notification.FinalStatus,
            FinalActorUserId: notification.FinalActorUserId,
            FinalActorPersonRefId: notification.FinalActorPersonRefId,
            FinalComment: notification.FinalComment,
            ResultPayloadJson: notification.ResultPayloadJson);

        LogEnqueuingEvent(nameof(ApprovalCompletedIntegrationEvent), notification.DocumentRefId.Value, tenantId);
        await outboxStore.AddAsync(integrationEvent, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(
        ApprovalNoticeRequestedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        string? tenantId = ResolveTenantId(notification.TenantId);
        string correlationId = notification.CorrelationId ?? notification.EventId.ToString();

        var integrationEvent = new ApprovalNoticeRequestedIntegrationEvent(
            Id: notification.EventId,
            OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
            TenantId: tenantId,
            CorrelationId: correlationId,
            Source: EventSource,
            DocumentRefId: notification.DocumentRefId.Value,
            RecipientUserId: notification.RecipientUserId,
            Title: notification.Title,
            Message: notification.Message,
            SourceUrl: notification.SourceUrl);

        LogEnqueuingEvent(nameof(ApprovalNoticeRequestedIntegrationEvent), notification.DocumentRefId.Value, tenantId);
        await outboxStore.AddAsync(integrationEvent, cancellationToken).ConfigureAwait(false);
    }

    private string? ResolveTenantId(string? domainEventTenantId) =>
        !string.IsNullOrWhiteSpace(domainEventTenantId)
            ? domainEventTenantId
            : multiTenantContextAccessor.MultiTenantContext?.TenantInfo?.Id;

    [LoggerMessage(Level = LogLevel.Information, Message = "Enqueuing {EventName} into outbox for ApprovalDocument {DocumentRefId} (TenantId={TenantId}).")]
    private partial void LogEnqueuingEvent(string eventName, string documentRefId, string? tenantId);
}
