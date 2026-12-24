using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.LegalEntities.Events;

public sealed record LegalEntityProfileUpdatedDomainEvent(
    Guid LegalEntityId,
    string? TradeName,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);