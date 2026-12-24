using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.CoreAi.Domain.Chats.Events;

public sealed record ChatCreatedDomainEvent(
    Guid ChatId,
    string Name,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);