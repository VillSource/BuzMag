using FSH.Framework.Core.Domain;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public sealed record WorkerHiredDomainEvent(
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string Status,
    DateTimeOffset EffectiveDateUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record WorkerStatusChangedDomainEvent(
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string PreviousStatus,
    string NewStatus,
    DateTimeOffset EffectiveDateUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record WorkerTerminatedDomainEvent(
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string? UserId,
    string LegalEntityRefId,
    string WorkerCode,
    DateTimeOffset TerminationDateUtc,
    string TerminationCategory,
    string? Reason,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
