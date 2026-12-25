using FSH.Framework.Eventing.Abstractions;

namespace Villsource.BuzMag.TimeAttendance.Contracts.Events;

public sealed record HolidayWorkConfirmedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string EmployeeRefId,
    DateOnly WorkDate,
    string? ShiftDefinitionRefId,
    int WorkedMinutes,
    string? HolidayName) : IIntegrationEvent;
