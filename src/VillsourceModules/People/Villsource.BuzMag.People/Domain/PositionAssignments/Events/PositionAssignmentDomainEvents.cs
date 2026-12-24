using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.People.Domain.PositionAssignments;

public sealed record WorkerPositionAssignedDomainEvent(
    Guid PositionAssignmentId,
    string PositionAssignmentRefId,
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record WorkerPositionEndedDomainEvent(
    Guid PositionAssignmentId,
    string PositionAssignmentRefId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string PositionRefId,
    DateTimeOffset EffectiveToUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
