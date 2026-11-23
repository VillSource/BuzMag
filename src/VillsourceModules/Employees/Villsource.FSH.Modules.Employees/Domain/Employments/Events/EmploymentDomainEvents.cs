using FSH.Framework.Core.Domain;

namespace Villsource.FSH.Modules.Employees.Domain.Employments.Events;

public sealed record EmploymentAssignedDomainEvent(
    Guid EmploymentId,
    string EmploymentRefId,
    Guid EmployeeId,
    string EmployeeRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmploymentUpdatedDomainEvent(
    Guid EmploymentId,
    string EmploymentRefId,
    Guid EmployeeId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmploymentEndedDomainEvent(
    Guid EmploymentId,
    string EmploymentRefId,
    Guid EmployeeId,
    string EmployeeRefId,
    string PositionRefId,
    DateTimeOffset EffectiveTo,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record EmploymentDeletedDomainEvent(
    Guid EmploymentId,
    string EmploymentRefId,
    Guid EmployeeId,
    string PositionRefId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
