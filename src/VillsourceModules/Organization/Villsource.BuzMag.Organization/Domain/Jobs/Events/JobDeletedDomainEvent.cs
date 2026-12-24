using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.Jobs.Events;

public sealed record JobDeletedDomainEvent(
    Guid JobId,
    string Code,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);