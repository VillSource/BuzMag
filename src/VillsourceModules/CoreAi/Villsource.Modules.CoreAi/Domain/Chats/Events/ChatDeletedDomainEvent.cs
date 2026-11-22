using FSH.Framework.Core.Domain;

namespace Villsource.Modules.CoreAi.Domain.Chats.Events;

public sealed record ChatDeletedDomainEvent(
    Guid ChatId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);