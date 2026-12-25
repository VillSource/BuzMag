using FSH.Framework.Eventing.Abstractions;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.TimeAttendance.Contracts.Events;

namespace Villsource.BuzMag.Leave.Events;

#pragma warning disable CA1711 // Matches repository IIntegrationEventHandler<T> naming convention.
public sealed partial class HolidayWorkConfirmedIntegrationEventHandler(
    ILogger<HolidayWorkConfirmedIntegrationEventHandler> logger)
    : IIntegrationEventHandler<HolidayWorkConfirmedIntegrationEvent>
#pragma warning restore CA1711
{
    public Task HandleAsync(HolidayWorkConfirmedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        LogHolidayWorkConfirmed(
            @event.Id,
            @event.EmployeeRefId,
            @event.WorkDate,
            @event.WorkedMinutes,
            @event.HolidayName);

        // Automated COMP_OFF_GRANT ledger entry generation will be enabled once policy grant rules are configured.
        return Task.CompletedTask;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Received HolidayWorkConfirmedIntegrationEvent {EventId} for employee {EmployeeRefId} on {WorkDate} ({WorkedMinutes} min, holiday: {HolidayName}).")]
    private partial void LogHolidayWorkConfirmed(
        Guid eventId,
        string employeeRefId,
        DateOnly workDate,
        int workedMinutes,
        string? holidayName);
}
