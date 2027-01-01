using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

internal static class LeaveTypeMapper
{
    public static LeaveTypeDto ToDto(LeaveType entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return new LeaveTypeDto(
            entity.ReferenceId.Value,
            entity.Code.Value,
            entity.Name,
            entity.InternationalName,
            entity.IsPaid,
            entity.AllowFullDay,
            entity.AllowHalfDay,
            entity.AllowHour,
            entity.CountWeeklyOffAsLeave,
            entity.CountPublicHolidayAsLeave,
            entity.RequiresAttachment,
            entity.AllowNegativeBalance,
            entity.IsCompOff,
            entity.IsActive);
    }

    public static IQueryable<LeaveTypeDto> ProjectToDto(this IQueryable<LeaveType> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        return query.Select(x => new LeaveTypeDto(
            x.ReferenceId.Value,
            x.Code.Value,
            x.Name,
            x.InternationalName,
            x.IsPaid,
            x.AllowFullDay,
            x.AllowHalfDay,
            x.AllowHour,
            x.CountWeeklyOffAsLeave,
            x.CountPublicHolidayAsLeave,
            x.RequiresAttachment,
            x.AllowNegativeBalance,
            x.IsCompOff,
            x.IsActive));
    }
}
