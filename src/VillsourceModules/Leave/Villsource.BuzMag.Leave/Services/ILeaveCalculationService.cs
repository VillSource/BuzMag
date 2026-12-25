using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;

namespace Villsource.BuzMag.Leave.Services;

public interface ILeaveCalculationService
{
    Task<LeaveCalculationResultDto> CalculateAsync(
        string employeeRefId,
        Guid leaveTypeId,
        DateOnly startDate,
        DateOnly endDate,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay = null,
        Guid? excludeLeaveRequestId = null,
        CancellationToken cancellationToken = default);
}
