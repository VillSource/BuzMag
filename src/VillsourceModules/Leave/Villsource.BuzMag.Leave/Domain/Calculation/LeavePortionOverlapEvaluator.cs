using Villsource.BuzMag.Leave.Contracts.Constants;

namespace Villsource.BuzMag.Leave.Domain.Calculation;

public static class LeavePortionOverlapEvaluator
{
    public static bool PortionsOverlap(LeaveDayPortion requested, LeaveDayPortion existing)
    {
        ArgumentNullException.ThrowIfNull(requested);
        ArgumentNullException.ThrowIfNull(existing);

        if (requested == LeaveDayPortion.FullDay || requested == LeaveDayPortion.Hours)
        {
            return true;
        }

        if (existing == LeaveDayPortion.FullDay || existing == LeaveDayPortion.Hours)
        {
            return true;
        }

        return requested == existing;
    }
}
