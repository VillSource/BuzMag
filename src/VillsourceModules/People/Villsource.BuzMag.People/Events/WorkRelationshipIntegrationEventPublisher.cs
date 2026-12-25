using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.People.Contracts.Events;
using Villsource.BuzMag.People.Domain.WorkRelationships;
using Villsource.BuzMag.People.Events.Mappers;

namespace Villsource.BuzMag.People.Events;

public sealed partial class WorkRelationshipIntegrationEventPublisher(
    IEventBus eventBus,
    ILogger<WorkRelationshipIntegrationEventPublisher> logger) :
    INotificationHandler<WorkerHiredDomainEvent>,
    INotificationHandler<WorkerStatusChangedDomainEvent>,
    INotificationHandler<WorkerTerminatedDomainEvent>
{
    public async ValueTask Handle(WorkerHiredDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerHiredIntegrationEvent), n.WorkRelationshipRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerStatusChangedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerStatusChangedIntegrationEvent), n.WorkRelationshipRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerTerminatedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerTerminatedIntegrationEvent), n.WorkRelationshipRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Publishing {EventName} for {ReferenceId}")]
    private partial void LogPublishing(string eventName, string referenceId);
}
