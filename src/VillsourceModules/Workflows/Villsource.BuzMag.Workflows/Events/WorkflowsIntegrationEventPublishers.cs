using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

namespace Villsource.BuzMag.Workflows.Events;

public sealed partial class WorkflowsIntegrationEventPublishers(
    IPublisher publisher,
    ILogger<WorkflowsIntegrationEventPublishers> logger) :
    INotificationHandler<WorkflowTaskStatusUpdatedDomainEvent>
{
    public async ValueTask Handle(
        WorkflowTaskStatusUpdatedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        
        LogPublishingWorkflowstatusupdatedintegrationeventForTaskCorrelationId(domainEvent.CorrelationId);

        var @event = new WorkflowStatusUpdatedIntegrationEvent(
            Id: domainEvent.EventId,
            OccurredOnUtc: domainEvent.OccurredOnUtc.UtcDateTime,
            TenantId: domainEvent.TenantId,
            CorrelationId: domainEvent.EventId.ToString(),
            Source: domainEvent.SourceName,
            ObjectType: domainEvent.ObjectType,
            WorkflowInstanceId: domainEvent.WorkflowInstanceId,
            Status: domainEvent.Status,
            Context: domainEvent.Context);

        await publisher.Publish(@event, cancellationToken);
    }

    [LoggerMessage(LogLevel.Information, "Publishing WorkflowStatusUpdatedIntegrationEvent for Task {CorrelationId}")]
    partial void LogPublishingWorkflowstatusupdatedintegrationeventForTaskCorrelationId(string? correlationId);
}