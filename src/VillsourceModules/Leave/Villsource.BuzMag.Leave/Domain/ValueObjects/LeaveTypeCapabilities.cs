using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;

namespace Villsource.BuzMag.Leave.Domain.ValueObjects;

public sealed record LeaveTypeCapabilities(
    bool IsPaid = true,
    bool AllowFullDay = true,
    bool AllowHalfDay = false,
    bool AllowHour = false,
    bool CountWeeklyOffAsLeave = false,
    bool CountPublicHolidayAsLeave = false,
    bool RequiresAttachment = false,
    bool AllowNegativeBalance = false,
    bool IsCompOff = false)
{
    public string? GetPortionViolation(LeaveCode code, LeaveDayPortion portion, decimal? requestedHoursPerDay)
    {
        ArgumentNullException.ThrowIfNull(portion);

        if (portion == LeaveDayPortion.FullDay)
        {
            return AllowFullDay ? null : $"Leave type '{code.Value}' does not allow full-day requests.";
        }

        if (portion == LeaveDayPortion.FirstHalf || portion == LeaveDayPortion.SecondHalf)
        {
            return AllowHalfDay ? null : $"Leave type '{code.Value}' does not allow half-day requests.";
        }

        if (!AllowHour)
        {
            return $"Leave type '{code.Value}' does not allow hourly requests.";
        }

        return requestedHoursPerDay is null or <= 0m
            ? "Requested hours per day must be greater than zero for hourly leave requests."
            : null;
    }

    public bool ShouldCountDayType(string dayTypeKey)
    {
        if (EqualsDayType(dayTypeKey, EffectiveDayType.WorkingDay.Key)
            || EqualsDayType(dayTypeKey, EffectiveDayType.HolidayWorkingDay.Key))
        {
            return true;
        }

        if (EqualsDayType(dayTypeKey, EffectiveDayType.WeeklyOff.Key))
        {
            return CountWeeklyOffAsLeave;
        }

        if (EqualsDayType(dayTypeKey, EffectiveDayType.PublicHolidayOff.Key))
        {
            return CountPublicHolidayAsLeave;
        }

        return false;
    }

    public bool IsMissingRequiredAttachment(int attachmentCount) =>
        RequiresAttachment && attachmentCount == 0;

    private static bool EqualsDayType(string actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
}
