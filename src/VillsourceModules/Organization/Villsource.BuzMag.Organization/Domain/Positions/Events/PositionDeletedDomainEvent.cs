using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.Positions.Events;

public sealed record PositionDeletedDomainEvent(
    Guid PositionId,
    Guid LegalEntityId,
    string Code,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);