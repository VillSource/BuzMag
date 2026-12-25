using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.OrganizationUnits.Events;

public sealed record OrganizationUnitStatusChangedDomainEvent(
    Guid OrganizationUnitId,
    bool IsActive,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);