using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;

namespace Villsource.BuzMag.Leave.Domain.Calculation;

public sealed record ScheduleDaySlot(
    DateOnly Date,
    string DayType,
    string? ShiftDefinitionRefId);

public sealed record ExistingLeaveDayConflictCandidate(
    LeaveRequestNo RequestNo,
    LeaveRequestStatus Status,
    DateOnly LeaveDate,
    LeaveDayPortion Portion);

public sealed record LeaveScheduleEvaluationInput(
    EmployeeRefId EmployeeRefId,
    LeaveType LeaveType,
    bool BlockOnUnscheduledDay,
    LeaveDateRange DateRange,
    LeaveDayPortion Portion,
    decimal? RequestedHoursPerDay,
    decimal AvailableBalance,
    IReadOnlyList<ScheduleDaySlot> ScheduleDays,
    IReadOnlyList<ExistingLeaveDayConflictCandidate> ExistingActiveDays);

public sealed record LeaveScheduleEvaluationResult(
    EmployeeRefId EmployeeRefId,
    LeaveTypeRefId LeaveTypeRefId,
    PolicyYear PolicyYear,
    LeaveDateRange DateRange,
    LeaveDayPortion Portion,
    LeaveUnitType UnitType,
    LeaveUnits TotalUnits,
    decimal AvailableBalance,
    bool HasSufficientBalance,
    bool HasOverlap,
    IReadOnlyList<CalculatedLeaveDaySpec> Days,
    IReadOnlyList<string> OverlapErrors,
    IReadOnlyList<string> RuleErrors,
    IReadOnlyList<string> AllValidationErrors);

public static class LeaveScheduleEvaluator
{
    public const string InsufficientBalancePrefix = "Insufficient leave balance.";

    public static LeaveScheduleEvaluationResult Evaluate(LeaveScheduleEvaluationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var ruleErrors = new List<string>();
        var overlapErrors = new List<string>();
        var balanceErrors = new List<string>();

        LeaveUnitType unitType = LeaveDurationSpec.ResolveUnitType(input.Portion);
        string? portionViolation = input.LeaveType.Capabilities.GetPortionViolation(
            input.LeaveType.Code,
            input.Portion,
            input.RequestedHoursPerDay);

        if (portionViolation is not null)
        {
            ruleErrors.Add(portionViolation);
        }

        IReadOnlyList<CalculatedLeaveDaySpec> calculatedDays = EvaluateDays(input, ruleErrors);
        IReadOnlyList<string> foundOverlaps = FindOverlapErrors(
            calculatedDays,
            input.Portion,
            input.ExistingActiveDays);
        overlapErrors.AddRange(foundOverlaps);

        LeaveUnits totalUnits = LeaveUnits.From(calculatedDays.Sum(d => d.DeductedUnits.Value));
        if (!totalUnits.IsPositive)
        {
            ruleErrors.Add("Calculated leave duration must be greater than zero.");
        }

        bool hasSufficientBalance = input.LeaveType.AllowNegativeBalance
                                    || input.AvailableBalance >= totalUnits.Value;
        if (!hasSufficientBalance)
        {
            balanceErrors.Add(
                $"{InsufficientBalancePrefix} Available: {input.AvailableBalance:0.####}, requested: {totalUnits.Value:0.####}.");
        }

        var allErrors = new List<string>(ruleErrors.Count + overlapErrors.Count + balanceErrors.Count);
        allErrors.AddRange(ruleErrors);
        allErrors.AddRange(overlapErrors);
        allErrors.AddRange(balanceErrors);

        return new LeaveScheduleEvaluationResult(
            input.EmployeeRefId,
            input.LeaveType.ReferenceId,
            input.DateRange.PolicyYear,
            input.DateRange,
            input.Portion,
            unitType,
            totalUnits,
            input.AvailableBalance,
            hasSufficientBalance,
            overlapErrors.Count > 0,
            calculatedDays,
            overlapErrors,
            ruleErrors,
            allErrors);
    }

    private static List<CalculatedLeaveDaySpec> EvaluateDays(
        LeaveScheduleEvaluationInput input,
        List<string> ruleErrors)
    {
        var result = new List<CalculatedLeaveDaySpec>(input.ScheduleDays.Count);

        foreach (ScheduleDaySlot day in input.ScheduleDays.OrderBy(d => d.Date))
        {
            bool wasCounted = EvaluateDayCounted(day, input.LeaveType.Capabilities, input.BlockOnUnscheduledDay, ruleErrors);
            LeaveUnits deductedUnits = CalculateDayUnits(wasCounted, input.Portion, input.RequestedHoursPerDay);
            ShiftDefinitionRefId? shiftRef = string.IsNullOrWhiteSpace(day.ShiftDefinitionRefId)
                ? null
                : ShiftDefinitionRefId.From(day.ShiftDefinitionRefId);

            result.Add(new CalculatedLeaveDaySpec(
                day.Date,
                input.Portion,
                deductedUnits,
                day.DayType,
                shiftRef,
                wasCounted));
        }

        return result;
    }

    private static bool EvaluateDayCounted(
        ScheduleDaySlot day,
        LeaveTypeCapabilities capabilities,
        bool blockOnUnscheduled,
        List<string> ruleErrors)
    {
        if (string.Equals(day.DayType, EffectiveDayType.Unscheduled.Key, StringComparison.OrdinalIgnoreCase))
        {
            if (blockOnUnscheduled)
            {
                ruleErrors.Add($"Date {day.Date:yyyy-MM-dd} is unscheduled and blocked by the active leave policy.");
            }

            return false;
        }

        return capabilities.ShouldCountDayType(day.DayType);
    }

    private static LeaveUnits CalculateDayUnits(
        bool wasCounted,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay)
    {
        if (!wasCounted)
        {
            return LeaveUnits.Zero;
        }

        if (portion == LeaveDayPortion.FullDay)
        {
            return LeaveUnits.From(1m);
        }

        if (portion == LeaveDayPortion.FirstHalf || portion == LeaveDayPortion.SecondHalf)
        {
            return LeaveUnits.From(0.5m);
        }

        return requestedHoursPerDay is > 0m ? LeaveUnits.From(requestedHoursPerDay.Value) : LeaveUnits.Zero;
    }

    private static List<string> FindOverlapErrors(
        IReadOnlyList<CalculatedLeaveDaySpec> calculatedDays,
        LeaveDayPortion requestedPortion,
        IReadOnlyList<ExistingLeaveDayConflictCandidate> existingActiveDays)
    {
        var countedDates = calculatedDays
            .Where(d => d.WasCounted)
            .Select(d => d.LeaveDate)
            .ToHashSet();

        if (countedDates.Count == 0 || existingActiveDays.Count == 0)
        {
            return [];
        }

        return existingActiveDays
            .Where(existing => countedDates.Contains(existing.LeaveDate)
                               && LeavePortionOverlapEvaluator.PortionsOverlap(requestedPortion, existing.Portion))
            .OrderBy(existing => existing.LeaveDate)
            .Select(conflict =>
                $"Leave overlaps an existing {conflict.Status.Key} request ({conflict.RequestNo.Value}) on {conflict.LeaveDate:yyyy-MM-dd} ({conflict.Portion.Key}).")
            .ToList();
    }
}
