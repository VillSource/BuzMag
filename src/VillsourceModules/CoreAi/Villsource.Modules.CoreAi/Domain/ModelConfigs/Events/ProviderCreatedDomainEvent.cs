using FSH.Framework.Core.Domain;

namespace Villsource.Modules.CoreAi.Domain.ModelConfigs.Events;

public sealed record ProviderCreatedDomainEvent(
    Guid ProviderId,
    string Name,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);