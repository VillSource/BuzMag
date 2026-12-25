using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.CoreAi.Domain.Chats.Events;

public sealed record ChatSummaryUpdatedDomainEvent(
    Guid ChatId,
    Guid SummarizeBeforeMessageId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);