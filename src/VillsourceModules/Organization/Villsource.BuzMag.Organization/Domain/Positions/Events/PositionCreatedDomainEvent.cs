using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.Positions.Events;

public sealed record PositionCreatedDomainEvent(
    Guid PositionId,
    Guid LegalEntityId,
    Guid OrgUnitId,
    Guid JobId,
    Guid JobGradeId,
    Guid? ReportsToPositionId,
    string Code,
    string Title,
    bool IsPrimaryLeadership,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);