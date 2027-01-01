using Villsource.BuzMag.Leave.Contracts.Constants;

namespace Villsource.BuzMag.Leave.Domain.ValueObjects;

public sealed record LeaveDurationSpec
{
    private LeaveDurationSpec(
        LeaveDayPortion portion,
        RequestedHours? requestedHoursPerDay,
        LeaveUnitType unitType)
    {
        Portion = portion;
        RequestedHoursPerDay = requestedHoursPerDay;
        UnitType = unitType;
    }

    public LeaveDayPortion Portion { get; }
    public RequestedHours? RequestedHoursPerDay { get; }
    public LeaveUnitType UnitType { get; }

    public static LeaveDurationSpec Create(LeaveDayPortion portion, decimal? requestedHoursPerDay = null)
    {
        ArgumentNullException.ThrowIfNull(portion);

        LeaveUnitType unitType = ResolveUnitType(portion);
        if (portion == LeaveDayPortion.Hours)
        {
            if (requestedHoursPerDay is null or <= 0m)
            {
                throw new ArgumentException(
                    "RequestedHoursPerDay must be greater than zero when Portion is HOURS.",
                    nameof(requestedHoursPerDay));
            }

            return new LeaveDurationSpec(portion, RequestedHours.From(requestedHoursPerDay.Value), unitType);
        }

        RequestedHours? optionalHours = requestedHoursPerDay is > 0m
            ? RequestedHours.From(requestedHoursPerDay.Value)
            : null;

        return new LeaveDurationSpec(portion, optionalHours, unitType);
    }

    public static LeaveUnitType ResolveUnitType(LeaveDayPortion portion)
    {
        ArgumentNullException.ThrowIfNull(portion);

        if (portion == LeaveDayPortion.Hours)
        {
            return LeaveUnitType.Hour;
        }

        if (portion == LeaveDayPortion.FirstHalf || portion == LeaveDayPortion.SecondHalf)
        {
            return LeaveUnitType.HalfDay;
        }

        return LeaveUnitType.FullDay;
    }

    public LeaveUnits CalculateUnitsForCountedDay()
    {
        if (Portion == LeaveDayPortion.FullDay)
        {
            return LeaveUnits.From(1m);
        }

        if (Portion == LeaveDayPortion.FirstHalf || Portion == LeaveDayPortion.SecondHalf)
        {
            return LeaveUnits.From(0.5m);
        }

        return RequestedHoursPerDay?.ToLeaveUnits() ?? LeaveUnits.Zero;
    }
}
