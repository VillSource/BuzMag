using System.Net;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;

namespace Villsource.BuzMag.Leave.Services;

public sealed class LeaveCalculationService(
    LeaveDbContext dbContext,
    ISender sender) : ILeaveCalculationService
{
    internal const string InsufficientBalancePrefix = "Insufficient leave balance.";

    public async Task<LeaveCalculationResultDto> CalculateAsync(
        string employeeRefId,
        Guid leaveTypeId,
        DateOnly startDate,
        DateOnly endDate,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay = null,
        Guid? excludeLeaveRequestId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(portion);

        if (string.IsNullOrWhiteSpace(employeeRefId))
        {
            throw new CustomException("EmployeeRefId is required.", [], HttpStatusCode.BadRequest);
        }

        string trimmedEmployeeRefId = employeeRefId.Trim();

        if (endDate < startDate)
        {
            throw new CustomException("End date cannot be earlier than start date.", [], HttpStatusCode.BadRequest);
        }

        var leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == leaveTypeId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{leaveTypeId}' was not found.");

        if (!leaveType.IsActive)
        {
            throw new CustomException($"Leave type '{leaveType.Code}' is inactive.", [], HttpStatusCode.UnprocessableEntity);
        }

        var policy = await dbContext.LeavePolicies
            .AsNoTracking()
            .Where(x => x.LeaveTypeId == leaveTypeId && x.IsActive)
            .OrderBy(x => x.Code)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        int policyYear = startDate.Year;
        var balance = await dbContext.LeaveBalances
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == trimmedEmployeeRefId && x.LeaveTypeId == leaveTypeId && x.PolicyYear == policyYear,
                cancellationToken)
            .ConfigureAwait(false);

        decimal availableBalance = balance is null
            ? 0m
            : balance.Entitled + balance.CarriedOver - balance.Used - balance.Pending - balance.Expired;

        var validationErrors = new List<string>();
        var unitType = ValidateAndResolveUnitType(leaveType, portion, requestedHoursPerDay, validationErrors);

        var scheduleDays = await sender
            .Send(new ResolveEmployeeScheduleQuery(trimmedEmployeeRefId, startDate, endDate), cancellationToken)
            .ConfigureAwait(false);

        bool blockOnUnscheduled = policy?.BlockOnUnscheduledDay ?? false;
        var calculatedDays = EvaluateDays(
            scheduleDays,
            leaveType,
            portion,
            requestedHoursPerDay,
            blockOnUnscheduled,
            validationErrors);

        bool hasOverlap = await DetectOverlapsAsync(
            trimmedEmployeeRefId,
            startDate,
            endDate,
            portion,
            excludeLeaveRequestId,
            calculatedDays,
            validationErrors,
            cancellationToken).ConfigureAwait(false);

        decimal totalUnits = calculatedDays.Sum(d => d.DeductedUnits);
        if (totalUnits <= 0m)
        {
            validationErrors.Add("Calculated leave duration must be greater than zero.");
        }

        bool hasSufficientBalance = leaveType.AllowNegativeBalance || availableBalance >= totalUnits;
        if (!hasSufficientBalance)
        {
            validationErrors.Add(
                $"{InsufficientBalancePrefix} Available: {availableBalance:0.####}, requested: {totalUnits:0.####}.");
        }

        return new LeaveCalculationResultDto(
            trimmedEmployeeRefId,
            leaveType.ReferenceId,
            policyYear,
            startDate,
            endDate,
            portion.Key,
            unitType.Key,
            totalUnits,
            availableBalance,
            hasSufficientBalance,
            hasOverlap,
            calculatedDays,
            validationErrors);
    }

    private static LeaveUnitType ValidateAndResolveUnitType(
        LeaveType leaveType,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay,
        List<string> validationErrors)
    {
        if (portion == LeaveDayPortion.FullDay)
        {
            if (!leaveType.AllowFullDay)
            {
                validationErrors.Add($"Leave type '{leaveType.Code}' does not allow full-day requests.");
            }

            return LeaveUnitType.FullDay;
        }

        if (portion == LeaveDayPortion.FirstHalf || portion == LeaveDayPortion.SecondHalf)
        {
            if (!leaveType.AllowHalfDay)
            {
                validationErrors.Add($"Leave type '{leaveType.Code}' does not allow half-day requests.");
            }

            return LeaveUnitType.HalfDay;
        }

        if (!leaveType.AllowHour)
        {
            validationErrors.Add($"Leave type '{leaveType.Code}' does not allow hourly requests.");
        }
        else if (requestedHoursPerDay is null or <= 0m)
        {
            validationErrors.Add("Requested hours per day must be greater than zero for hourly leave requests.");
        }

        return LeaveUnitType.Hour;
    }

    private static List<LeaveCalculationDayDto> EvaluateDays(
        IReadOnlyList<EffectiveDayScheduleDto> scheduleDays,
        LeaveType leaveType,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay,
        bool blockOnUnscheduled,
        List<string> validationErrors)
    {
        var result = new List<LeaveCalculationDayDto>(scheduleDays.Count);

        foreach (var day in scheduleDays.OrderBy(d => d.Date))
        {
            bool wasCounted = EvaluateDayCounted(day, leaveType, blockOnUnscheduled, validationErrors);
            decimal deductedUnits = CalculateDayUnits(wasCounted, portion, requestedHoursPerDay);

            result.Add(new LeaveCalculationDayDto(
                day.Date,
                portion.Key,
                deductedUnits,
                day.DayType,
                day.ShiftDefinitionRefId,
                wasCounted));
        }

        return result;
    }

    private static bool EvaluateDayCounted(
        EffectiveDayScheduleDto day,
        LeaveType leaveType,
        bool blockOnUnscheduled,
        List<string> validationErrors)
    {
        if (string.Equals(day.DayType, EffectiveDayType.WorkingDay.Key, StringComparison.OrdinalIgnoreCase)
            || string.Equals(day.DayType, EffectiveDayType.HolidayWorkingDay.Key, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(day.DayType, EffectiveDayType.WeeklyOff.Key, StringComparison.OrdinalIgnoreCase))
        {
            return leaveType.CountWeeklyOffAsLeave;
        }

        if (string.Equals(day.DayType, EffectiveDayType.PublicHolidayOff.Key, StringComparison.OrdinalIgnoreCase))
        {
            return leaveType.CountPublicHolidayAsLeave;
        }

        if (string.Equals(day.DayType, EffectiveDayType.Unscheduled.Key, StringComparison.OrdinalIgnoreCase))
        {
            if (blockOnUnscheduled)
            {
                validationErrors.Add(
                    $"Date {day.Date:yyyy-MM-dd} is unscheduled and blocked by the active leave policy.");
            }

            return false;
        }

        return false;
    }

    private static decimal CalculateDayUnits(
        bool wasCounted,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay)
    {
        if (!wasCounted)
        {
            return 0m;
        }

        if (portion == LeaveDayPortion.FullDay)
        {
            return 1m;
        }

        if (portion == LeaveDayPortion.FirstHalf || portion == LeaveDayPortion.SecondHalf)
        {
            return 0.5m;
        }

        return requestedHoursPerDay is > 0m ? requestedHoursPerDay.Value : 0m;
    }

    private async Task<bool> DetectOverlapsAsync(
        string employeeRefId,
        DateOnly startDate,
        DateOnly endDate,
        LeaveDayPortion requestedPortion,
        Guid? excludeLeaveRequestId,
        List<LeaveCalculationDayDto> calculatedDays,
        List<string> validationErrors,
        CancellationToken cancellationToken)
    {
        var countedDates = calculatedDays
            .Where(d => d.WasCounted)
            .Select(d => d.Date)
            .ToHashSet();

        if (countedDates.Count == 0)
        {
            return false;
        }

        var existingQuery =
            from day in dbContext.LeaveRequestDays.AsNoTracking()
            join req in dbContext.LeaveRequests.AsNoTracking()
                on day.LeaveRequestId equals req.Id
            where req.EmployeeRefId == employeeRefId
                  && (req.Status == LeaveRequestStatus.Submitted || req.Status == LeaveRequestStatus.Approved)
                  && day.LeaveDate >= startDate
                  && day.LeaveDate <= endDate
                  && day.WasCounted
            select new
            {
                req.Id,
                req.RequestNo,
                req.Status,
                day.LeaveDate,
                day.Portion
            };

        if (excludeLeaveRequestId.HasValue)
        {
            Guid excludedId = excludeLeaveRequestId.Value;
            existingQuery = existingQuery.Where(x => x.Id != excludedId);
        }

        var existingDays = await existingQuery.ToListAsync(cancellationToken).ConfigureAwait(false);
        var conflictingDays = existingDays
            .Where(existing => countedDates.Contains(existing.LeaveDate)
                               && PortionsOverlap(requestedPortion, existing.Portion))
            .OrderBy(existing => existing.LeaveDate)
            .ToList();

        foreach (var conflict in conflictingDays)
        {
            validationErrors.Add(
                $"Leave overlaps an existing {conflict.Status.Key} request ({conflict.RequestNo}) on {conflict.LeaveDate:yyyy-MM-dd} ({conflict.Portion.Key}).");
        }

        return conflictingDays.Count > 0;
    }

    private static bool PortionsOverlap(LeaveDayPortion requested, LeaveDayPortion existing)
    {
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
