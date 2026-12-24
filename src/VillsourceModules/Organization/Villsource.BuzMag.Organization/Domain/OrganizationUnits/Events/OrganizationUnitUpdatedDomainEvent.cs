using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.OrganizationUnits.Events;

public sealed record OrganizationUnitUpdatedDomainEvent(
    Guid OrganizationUnitId,
    string Code,
    string Name,
    string InternationalName,
    Guid OrganizationUnitTypeId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);