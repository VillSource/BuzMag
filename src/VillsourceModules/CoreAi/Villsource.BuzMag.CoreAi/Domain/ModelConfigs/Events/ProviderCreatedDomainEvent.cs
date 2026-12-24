using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.CoreAi.Domain.ModelConfigs.Events;

public sealed record ProviderCreatedDomainEvent(
    Guid ProviderId,
    string Name,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);