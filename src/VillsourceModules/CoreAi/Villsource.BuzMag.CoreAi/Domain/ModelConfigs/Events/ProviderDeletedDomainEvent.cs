using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.CoreAi.Domain.ModelConfigs.Events;

public sealed record ProviderDeletedDomainEvent(
    Guid ProviderId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);