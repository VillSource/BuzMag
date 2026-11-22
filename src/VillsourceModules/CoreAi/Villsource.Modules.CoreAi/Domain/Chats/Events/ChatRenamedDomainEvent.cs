using FSH.Framework.Core.Domain;

namespace Villsource.Modules.CoreAi.Domain.Chats.Events;

public sealed record ChatRenamedDomainEvent(
    Guid ChatId,
    string Name,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);