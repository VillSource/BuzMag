using FSH.Framework.Eventing.Abstractions;

namespace Villsource.BuzMag.Leave.Contracts.Events;

public sealed record LeaveRequestApprovedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string LeaveRequestRefId,
    string RequestNo,
    string EmployeeRefId,
    string LeaveTypeRefId,
    string LeaveTypeCode,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalUnits,
    string UnitType,
    string WorkflowInstanceId) : IIntegrationEvent;

public sealed record LeaveRequestCancelledIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string LeaveRequestRefId,
    string RequestNo,
    string EmployeeRefId,
    string? ActiveWorkflowInstanceId,
    string? Reason) : IIntegrationEvent;
