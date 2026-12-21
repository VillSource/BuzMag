using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.FSH.Modules.People.Contracts.Events;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.FSH.Modules.People.Domain.Persons.Events;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Events;

public sealed partial class PeopleIntegrationEventPublishers(
    IEventBus eventBus,
    ILogger<PeopleIntegrationEventPublishers> logger) :
    INotificationHandler<PersonCreatedDomainEvent>,
    INotificationHandler<PersonUpdatedDomainEvent>,
    INotificationHandler<PersonUserBoundDomainEvent>,
    INotificationHandler<PersonUserUnboundDomainEvent>,
    INotificationHandler<WorkerHiredDomainEvent>,
    INotificationHandler<WorkerStatusChangedDomainEvent>,
    INotificationHandler<WorkerTerminatedDomainEvent>,
    INotificationHandler<WorkerPositionAssignedDomainEvent>,
    INotificationHandler<WorkerPositionEndedDomainEvent>,
    INotificationHandler<WorkerCostAllocationScheduledDomainEvent>
{
    public async ValueTask Handle(PersonCreatedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonCreatedIntegrationEvent), n.PersonRefId);

        await eventBus.PublishAsync(
            new PersonCreatedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                FullName: n.FullName,
                InternationalFullName: n.InternationalFullName,
                PrimaryWorkEmail: n.PrimaryWorkEmail,
                UserId: n.UserId),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(PersonUpdatedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonUpdatedIntegrationEvent), n.PersonRefId);

        await eventBus.PublishAsync(
            new PersonUpdatedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                FullName: n.FullName,
                InternationalFullName: n.InternationalFullName,
                PrimaryWorkEmail: n.PrimaryWorkEmail),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(PersonUserBoundDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonUserBoundIntegrationEvent), n.PersonRefId);

        await eventBus.PublishAsync(
            new PersonUserBoundIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                UserId: n.UserId),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(PersonUserUnboundDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonUserUnboundIntegrationEvent), n.PersonRefId);

        await eventBus.PublishAsync(
            new PersonUserUnboundIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                PreviousUserId: n.PreviousUserId),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerHiredDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerHiredIntegrationEvent), n.WorkRelationshipRefId);

        await eventBus.PublishAsync(
            new WorkerHiredIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                WorkRelationshipId: n.WorkRelationshipId,
                WorkRelationshipRefId: n.WorkRelationshipRefId,
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                LegalEntityRefId: n.LegalEntityRefId,
                WorkerCode: n.WorkerCode,
                WorkerType: n.WorkerType,
                EngagementCategory: n.EngagementCategory,
                Status: n.Status,
                EffectiveDateUtc: n.EffectiveDateUtc),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerStatusChangedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerStatusChangedIntegrationEvent), n.WorkRelationshipRefId);

        await eventBus.PublishAsync(
            new WorkerStatusChangedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                WorkRelationshipId: n.WorkRelationshipId,
                WorkRelationshipRefId: n.WorkRelationshipRefId,
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                LegalEntityRefId: n.LegalEntityRefId,
                WorkerCode: n.WorkerCode,
                PreviousStatus: n.PreviousStatus,
                NewStatus: n.NewStatus,
                EffectiveDateUtc: n.EffectiveDateUtc),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerTerminatedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerTerminatedIntegrationEvent), n.WorkRelationshipRefId);

        await eventBus.PublishAsync(
            new WorkerTerminatedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                WorkRelationshipId: n.WorkRelationshipId,
                WorkRelationshipRefId: n.WorkRelationshipRefId,
                PersonId: n.PersonId,
                PersonRefId: n.PersonRefId,
                UserId: n.UserId,
                LegalEntityRefId: n.LegalEntityRefId,
                WorkerCode: n.WorkerCode,
                TerminationDateUtc: n.TerminationDateUtc,
                TerminationCategory: n.TerminationCategory,
                Reason: n.Reason),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerPositionAssignedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerPositionAssignedIntegrationEvent), n.PositionAssignmentRefId);

        await eventBus.PublishAsync(
            new WorkerPositionAssignedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                PositionAssignmentId: n.PositionAssignmentId,
                PositionAssignmentRefId: n.PositionAssignmentRefId,
                WorkRelationshipId: n.WorkRelationshipId,
                WorkRelationshipRefId: n.WorkRelationshipRefId,
                PersonRefId: n.PersonRefId,
                LegalEntityRefId: n.LegalEntityRefId,
                PositionRefId: n.PositionRefId,
                AssignmentType: n.AssignmentType,
                IsPrimary: n.IsPrimary,
                EffectiveFromUtc: n.EffectiveFromUtc,
                EffectiveToUtc: n.EffectiveToUtc),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerPositionEndedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerPositionEndedIntegrationEvent), n.PositionAssignmentRefId);

        await eventBus.PublishAsync(
            new WorkerPositionEndedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                PositionAssignmentId: n.PositionAssignmentId,
                PositionAssignmentRefId: n.PositionAssignmentRefId,
                WorkRelationshipRefId: n.WorkRelationshipRefId,
                PersonRefId: n.PersonRefId,
                PositionRefId: n.PositionRefId,
                EffectiveToUtc: n.EffectiveToUtc),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(WorkerCostAllocationScheduledDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(WorkerCostAllocationChangedIntegrationEvent), n.ScheduleRefId);

        await eventBus.PublishAsync(
            new WorkerCostAllocationChangedIntegrationEvent(
                Id: n.EventId,
                OccurredOnUtc: n.OccurredOnUtc.UtcDateTime,
                TenantId: n.TenantId,
                CorrelationId: n.EventId.ToString(),
                Source: nameof(PeopleIntegrationEventPublishers),
                ScheduleId: n.ScheduleId,
                ScheduleRefId: n.ScheduleRefId,
                WorkRelationshipRefId: n.WorkRelationshipRefId,
                PersonRefId: n.PersonRefId,
                LegalEntityRefId: n.LegalEntityRefId,
                EffectiveFromUtc: n.EffectiveFromUtc,
                EffectiveToUtc: n.EffectiveToUtc),
            cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Publishing {EventName} for {ReferenceId}")]
    private partial void LogPublishing(string eventName, string referenceId);
}
