using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Domain.Requests;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

internal static class LeaveRequestMapper
{
    public static LeaveRequestDto ToDto(LeaveRequest entity, string leaveTypeRefId)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return new LeaveRequestDto(
            entity.ReferenceId.Value,
            entity.RequestNo.Value,
            entity.EmployeeRefId.Value,
            leaveTypeRefId,
            entity.PolicyYear.Value,
            entity.StartDate,
            entity.EndDate,
            entity.Portion.Key,
            entity.RequestedHoursPerDay?.Value,
            entity.TotalUnits.Value,
            entity.UnitType.Key,
            entity.Reason,
            entity.AttachmentRefs,
            entity.Status.Key,
            entity.SubmittedAt,
            entity.CurrentWorkflowInstanceId?.Value,
            entity.ExternalWorkflowStatus,
            entity.Days
                .OrderBy(d => d.LeaveDate)
                .Select(ToDayDto)
                .ToList());
    }

    private static LeaveRequestDayDto ToDayDto(LeaveRequestDay day) => new(
        day.LeaveDate,
        day.Portion.Key,
        day.DeductedUnits.Value,
        day.ResolvedDayType,
        day.ShiftDefinitionRefId?.Value,
        day.WasCounted);
}
