using FSH.Framework.Core.Domain;

namespace Villsource.Modules.CoreAi.Domain.ModelConfigs.Events;

public sealed record ProviderApiKeyRotatedDomainEvent(
    Guid ProviderId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);