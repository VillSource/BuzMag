using FSH.Framework.Core.Domain;

namespace Villsource.FSH.Modules.Employees.Domain.Employees.Events;

public sealed record EmployeeCreatedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    string LegalEntityRefId,
    string EmployeeCode,
    string WorkEmail,
    string? UserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeUpdatedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    string LegalEntityRefId,
    string EmployeeCode,
    string WorkEmail,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeStatusChangedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    string PreviousStatus,
    string NewStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeUserBoundDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    string UserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeUserUnboundDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    string PreviousUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeActivatedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeDeactivatedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeTerminatedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    string? UserId,
    DateTimeOffset TerminationDate,
    string? Reason,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmployeeDeletedDomainEvent(
    Guid EmployeeId,
    string EmployeeRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
