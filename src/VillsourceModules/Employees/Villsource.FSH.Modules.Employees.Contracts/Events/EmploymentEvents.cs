using FSH.Framework.Eventing.Abstractions;

namespace Villsource.FSH.Modules.Employees.Contracts.Events;

public sealed record EmploymentAssignedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid EmploymentId,
    string EmploymentRefId,
    Guid EmployeeId,
    string EmployeeRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo) : IIntegrationEvent;

public sealed record EmploymentEndedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid EmploymentId,
    string EmploymentRefId,
    Guid EmployeeId,
    string EmployeeRefId,
    string PositionRefId,
    DateTimeOffset EffectiveTo) : IIntegrationEvent;

public sealed record ContractCreatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    string EmployeeRefId,
    Guid? EmploymentId,
    string ContractNumber,
    string ContractType,
    string Status) : IIntegrationEvent;

public sealed record ContractActivatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    Guid? EmploymentId,
    string ContractNumber) : IIntegrationEvent;

public sealed record ContractTerminatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid ContractId,
    string ContractRefId,
    Guid EmployeeId,
    Guid? EmploymentId,
    string ContractNumber,
    DateTimeOffset TerminationDate,
    string? Reason) : IIntegrationEvent;
