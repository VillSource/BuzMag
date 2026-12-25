using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.People.Contracts.Events;
using Villsource.BuzMag.People.Domain.CostAllocations;
using Villsource.BuzMag.People.Domain.PositionAssignments;
using Villsource.BuzMag.People.Events.Mappers;

namespace Villsource.BuzMag.People.Events;

public sealed partial class AssignmentAndCostingIntegrationEventPublisher(
    IEventBus eventBus,
    ILogger<AssignmentAndCostingIntegrationEventPublisher> logger) :
    INotificationHandler<WorkerPositionAssignedDomainEvent>,
    INotificationHandler<WorkerPositionEndedDomainEvent>,
    INotificationHandler<WorkerCostAllocationScheduledDomainEvent>
{
    public async ValueTask Handle(WorkerPositionAssignedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerPositionAssignedIntegrationEvent), n.PositionAssignmentRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerPositionEndedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerPositionEndedIntegrationEvent), n.PositionAssignmentRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerCostAllocationScheduledDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerCostAllocationChangedIntegrationEvent), n.ScheduleRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Publishing {EventName} for {ReferenceId}")]
    private partial void LogPublishing(string eventName, string referenceId);
}
