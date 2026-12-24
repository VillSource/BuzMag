using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.FSH.Modules.People.Contracts.Events;
using Villsource.FSH.Modules.People.Domain.Persons.Events;
using Villsource.FSH.Modules.People.Events.Mappers;

namespace Villsource.FSH.Modules.People.Events;

public sealed partial class PersonIntegrationEventPublisher(
    IEventBus eventBus,
    ILogger<PersonIntegrationEventPublisher> logger) :
    INotificationHandler<PersonCreatedDomainEvent>,
    INotificationHandler<PersonUpdatedDomainEvent>,
    INotificationHandler<PersonUserBoundDomainEvent>,
    INotificationHandler<PersonUserUnboundDomainEvent>
{
    public async ValueTask Handle(PersonCreatedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonCreatedIntegrationEvent), n.PersonRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(PersonUpdatedDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonUpdatedIntegrationEvent), n.PersonRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(PersonUserBoundDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonUserBoundIntegrationEvent), n.PersonRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(PersonUserUnboundDomainEvent n, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(n);
        LogPublishing(nameof(PersonUserUnboundIntegrationEvent), n.PersonRefId);
        await eventBus.PublishAsync(n.ToIntegrationEvent(), cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Publishing {EventName} for {ReferenceId}")]
    private partial void LogPublishing(string eventName, string referenceId);
}
