using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.Events;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.FSH.Modules.People.Domain.Persons.Events;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Events.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PeopleIntegrationEventMapper
{
    private const string EventSource = "PeopleIntegrationEventPublisher";

    [MapProperty(nameof(PersonCreatedDomainEvent.EventId), nameof(PersonCreatedIntegrationEvent.Id))]
    [MapProperty(nameof(PersonCreatedDomainEvent.OccurredOnUtc), nameof(PersonCreatedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(PersonCreatedDomainEvent.EventId), nameof(PersonCreatedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(PersonCreatedIntegrationEvent.Source), EventSource)]
    internal static partial PersonCreatedIntegrationEvent ToIntegrationEvent(this PersonCreatedDomainEvent domainEvent);

    [MapProperty(nameof(PersonUpdatedDomainEvent.EventId), nameof(PersonUpdatedIntegrationEvent.Id))]
    [MapProperty(nameof(PersonUpdatedDomainEvent.OccurredOnUtc), nameof(PersonUpdatedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(PersonUpdatedDomainEvent.EventId), nameof(PersonUpdatedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(PersonUpdatedIntegrationEvent.Source), EventSource)]
    internal static partial PersonUpdatedIntegrationEvent ToIntegrationEvent(this PersonUpdatedDomainEvent domainEvent);

    [MapProperty(nameof(PersonUserBoundDomainEvent.EventId), nameof(PersonUserBoundIntegrationEvent.Id))]
    [MapProperty(nameof(PersonUserBoundDomainEvent.OccurredOnUtc), nameof(PersonUserBoundIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(PersonUserBoundDomainEvent.EventId), nameof(PersonUserBoundIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(PersonUserBoundIntegrationEvent.Source), EventSource)]
    internal static partial PersonUserBoundIntegrationEvent ToIntegrationEvent(this PersonUserBoundDomainEvent domainEvent);

    [MapProperty(nameof(PersonUserUnboundDomainEvent.EventId), nameof(PersonUserUnboundIntegrationEvent.Id))]
    [MapProperty(nameof(PersonUserUnboundDomainEvent.OccurredOnUtc), nameof(PersonUserUnboundIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(PersonUserUnboundDomainEvent.EventId), nameof(PersonUserUnboundIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(PersonUserUnboundIntegrationEvent.Source), EventSource)]
    internal static partial PersonUserUnboundIntegrationEvent ToIntegrationEvent(this PersonUserUnboundDomainEvent domainEvent);

    [MapProperty(nameof(WorkerHiredDomainEvent.EventId), nameof(WorkerHiredIntegrationEvent.Id))]
    [MapProperty(nameof(WorkerHiredDomainEvent.OccurredOnUtc), nameof(WorkerHiredIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(WorkerHiredDomainEvent.EventId), nameof(WorkerHiredIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(WorkerHiredIntegrationEvent.Source), EventSource)]
    internal static partial WorkerHiredIntegrationEvent ToIntegrationEvent(this WorkerHiredDomainEvent domainEvent);

    [MapProperty(nameof(WorkerStatusChangedDomainEvent.EventId), nameof(WorkerStatusChangedIntegrationEvent.Id))]
    [MapProperty(nameof(WorkerStatusChangedDomainEvent.OccurredOnUtc), nameof(WorkerStatusChangedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(WorkerStatusChangedDomainEvent.EventId), nameof(WorkerStatusChangedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(WorkerStatusChangedIntegrationEvent.Source), EventSource)]
    internal static partial WorkerStatusChangedIntegrationEvent ToIntegrationEvent(this WorkerStatusChangedDomainEvent domainEvent);

    [MapProperty(nameof(WorkerTerminatedDomainEvent.EventId), nameof(WorkerTerminatedIntegrationEvent.Id))]
    [MapProperty(nameof(WorkerTerminatedDomainEvent.OccurredOnUtc), nameof(WorkerTerminatedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(WorkerTerminatedDomainEvent.EventId), nameof(WorkerTerminatedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(WorkerTerminatedIntegrationEvent.Source), EventSource)]
    internal static partial WorkerTerminatedIntegrationEvent ToIntegrationEvent(this WorkerTerminatedDomainEvent domainEvent);

    [MapProperty(nameof(WorkerPositionAssignedDomainEvent.EventId), nameof(WorkerPositionAssignedIntegrationEvent.Id))]
    [MapProperty(nameof(WorkerPositionAssignedDomainEvent.OccurredOnUtc), nameof(WorkerPositionAssignedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(WorkerPositionAssignedDomainEvent.EventId), nameof(WorkerPositionAssignedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(WorkerPositionAssignedIntegrationEvent.Source), EventSource)]
    internal static partial WorkerPositionAssignedIntegrationEvent ToIntegrationEvent(this WorkerPositionAssignedDomainEvent domainEvent);

    [MapProperty(nameof(WorkerPositionEndedDomainEvent.EventId), nameof(WorkerPositionEndedIntegrationEvent.Id))]
    [MapProperty(nameof(WorkerPositionEndedDomainEvent.OccurredOnUtc), nameof(WorkerPositionEndedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(WorkerPositionEndedDomainEvent.EventId), nameof(WorkerPositionEndedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(WorkerPositionEndedIntegrationEvent.Source), EventSource)]
    internal static partial WorkerPositionEndedIntegrationEvent ToIntegrationEvent(this WorkerPositionEndedDomainEvent domainEvent);

    [MapProperty(nameof(WorkerCostAllocationScheduledDomainEvent.EventId), nameof(WorkerCostAllocationChangedIntegrationEvent.Id))]
    [MapProperty(nameof(WorkerCostAllocationScheduledDomainEvent.OccurredOnUtc), nameof(WorkerCostAllocationChangedIntegrationEvent.OccurredOnUtc), Use = nameof(ToUtcDateTime))]
    [MapProperty(nameof(WorkerCostAllocationScheduledDomainEvent.EventId), nameof(WorkerCostAllocationChangedIntegrationEvent.CorrelationId), Use = nameof(GuidToString))]
    [MapValue(nameof(WorkerCostAllocationChangedIntegrationEvent.Source), EventSource)]
    internal static partial WorkerCostAllocationChangedIntegrationEvent ToIntegrationEvent(this WorkerCostAllocationScheduledDomainEvent domainEvent);

    private static DateTime ToUtcDateTime(DateTimeOffset value) => value.UtcDateTime;
    private static string GuidToString(Guid value) => value.ToString();
}
