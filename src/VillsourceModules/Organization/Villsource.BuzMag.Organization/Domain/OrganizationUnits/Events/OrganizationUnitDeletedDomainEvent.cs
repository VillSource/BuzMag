using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.OrganizationUnits.Events;

public sealed record OrganizationUnitDeletedDomainEvent(
    Guid OrganizationUnitId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);