using FSH.Framework.Core.Domain;

namespace Villsource.FSH.Modules.Employees.Domain.Contracts.Events;

public sealed record ContractCreatedDomainEvent(
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    string EmployeeRefId,
    Guid? EmploymentId,
    string ContractNumber,
    string ContractType,
    string Status,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record ContractUpdatedDomainEvent(
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    Guid? EmploymentId,
    string ContractNumber,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record ContractActivatedDomainEvent(
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    Guid? EmploymentId,
    string ContractNumber,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record ContractTerminatedDomainEvent(
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    Guid? EmploymentId,
    string ContractNumber,
    DateTimeOffset TerminationDate,
    string? Reason,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record ContractDeletedDomainEvent(
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    string ContractNumber,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
