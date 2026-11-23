using FSH.Framework.Eventing.Abstractions;

namespace Villsource.FSH.Modules.Employees.Contracts.Events;

public sealed record EmployeeCreatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid EmployeeId,
    string EmployeeRefId,
    string LegalEntityRefId,
    string EmployeeCode,
    string WorkEmail,
    string? UserId) : IIntegrationEvent;
