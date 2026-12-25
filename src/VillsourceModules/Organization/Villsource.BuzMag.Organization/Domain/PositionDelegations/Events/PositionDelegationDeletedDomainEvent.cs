using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.PositionDelegations.Events;

public sealed record PositionDelegationDeletedDomainEvent(
    Guid PositionDelegationId,
    Guid LegalEntityId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);