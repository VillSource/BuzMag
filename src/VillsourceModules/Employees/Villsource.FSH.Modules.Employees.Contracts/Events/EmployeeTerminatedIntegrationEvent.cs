using FSH.Framework.Eventing.Abstractions;

namespace Villsource.FSH.Modules.Employees.Contracts.Events;

public sealed record EmployeeTerminatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid EmployeeId,
    string EmployeeRefId,
    string? UserId,
    DateTimeOffset TerminationDate,
    string? Reason) : IIntegrationEvent;
