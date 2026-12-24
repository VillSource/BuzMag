using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.LegalEntities.Events;

public sealed record LegalEntityCreatedDomainEvent(
    Guid LegalEntityId,
    string Code,
    string CountryCode,
    string LegalName,
    string InternationalName,
    string TaxId,
    string? RegistrationNumber,
    string BaseCurrency,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);