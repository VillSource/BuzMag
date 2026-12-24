using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.Jobs.Events;

public sealed record JobCreatedDomainEvent(
    Guid JobId,
    string Code,
    string Name,
    Guid DefaultJobGradeId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);