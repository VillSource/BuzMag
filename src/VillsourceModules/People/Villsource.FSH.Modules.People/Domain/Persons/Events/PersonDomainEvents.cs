using FSH.Framework.Core.Domain;

namespace Villsource.FSH.Modules.People.Domain.Persons.Events;

public sealed record PersonCreatedDomainEvent(
    Guid PersonId,
    string PersonRefId,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail,
    string? UserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record PersonUpdatedDomainEvent(
    Guid PersonId,
    string PersonRefId,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record PersonUserBoundDomainEvent(
    Guid PersonId,
    string PersonRefId,
    string UserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record PersonUserUnboundDomainEvent(
    Guid PersonId,
    string PersonRefId,
    string PreviousUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record PersonActivatedDomainEvent(
    Guid PersonId,
    string PersonRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record PersonDeactivatedDomainEvent(
    Guid PersonId,
    string PersonRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record PersonDeletedDomainEvent(
    Guid PersonId,
    string PersonRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
