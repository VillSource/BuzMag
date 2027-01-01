using System.Net;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Calculation;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;

namespace Villsource.BuzMag.Leave.Services;

public sealed class LeaveCalculationService(
    LeaveDbContext dbContext,
    ISender sender) : ILeaveCalculationService
{
    public const string InsufficientBalancePrefix = LeaveScheduleEvaluator.InsufficientBalancePrefix;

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

        EmployeeRefId parsedEmployeeRefId = ParseEmployeeRefId(employeeRefId);
        LeaveDateRange dateRange = ParseDateRange(startDate, endDate);
        LeaveTypeId typedLeaveTypeId = ParseLeaveTypeId(leaveTypeId);
        LeaveRequestId? typedExcludeId = excludeLeaveRequestId.HasValue && excludeLeaveRequestId.Value != Guid.Empty
            ? LeaveRequestId.From(excludeLeaveRequestId.Value)
            : null;

        CalculationContext context = await LoadContextAsync(
            parsedEmployeeRefId,
            typedLeaveTypeId,
            dateRange.PolicyYear,
            cancellationToken).ConfigureAwait(false);

        IReadOnlyList<EffectiveDayScheduleDto> scheduleDays = await sender
            .Send(new ResolveEmployeeScheduleQuery(parsedEmployeeRefId.Value, dateRange.StartDate, dateRange.EndDate), cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<ExistingLeaveDayConflictCandidate> existingDays = await LoadExistingActiveDaysAsync(
            parsedEmployeeRefId,
            dateRange,
            typedExcludeId,
            cancellationToken).ConfigureAwait(false);

        var evaluation = LeaveScheduleEvaluator.Evaluate(new LeaveScheduleEvaluationInput(
            parsedEmployeeRefId,
            context.LeaveType,
            context.BlockOnUnscheduledDay,
            dateRange,
            portion,
            requestedHoursPerDay,
            context.AvailableBalance,
            scheduleDays.Select(d => new ScheduleDaySlot(d.Date, d.DayType, d.ShiftDefinitionRefId)).ToList(),
            existingDays));

        return MapToDto(evaluation);
    }

    private async Task<CalculationContext> LoadContextAsync(
        EmployeeRefId employeeRefId,
        LeaveTypeId leaveTypeId,
        PolicyYear policyYear,
        CancellationToken cancellationToken)
    {
        LeaveType leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == leaveTypeId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{leaveTypeId.Value}' was not found.");

        if (!leaveType.IsActive)
        {
            throw new CustomException($"Leave type '{leaveType.Code.Value}' is inactive.", [], HttpStatusCode.UnprocessableEntity);
        }

        bool blockOnUnscheduled = await dbContext.LeavePolicies
            .AsNoTracking()
            .Where(x => x.LeaveTypeId == leaveTypeId && x.IsActive)
            .OrderBy(x => x.Code)
            .Select(x => (bool?)x.BlockOnUnscheduledDay)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false) ?? false;

        var balance = await dbContext.LeaveBalances
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == employeeRefId && x.LeaveTypeId == leaveTypeId && x.PolicyYear == policyYear,
                cancellationToken)
            .ConfigureAwait(false);

        return new CalculationContext(leaveType, blockOnUnscheduled, balance?.Available ?? 0m);
    }

    private async Task<IReadOnlyList<ExistingLeaveDayConflictCandidate>> LoadExistingActiveDaysAsync(
        EmployeeRefId employeeRefId,
        LeaveDateRange dateRange,
        LeaveRequestId? excludeLeaveRequestId,
        CancellationToken cancellationToken)
    {
        var query =
            from day in dbContext.LeaveRequestDays.AsNoTracking()
            join req in dbContext.LeaveRequests.AsNoTracking()
                on day.LeaveRequestId equals req.Id
            where req.EmployeeRefId == employeeRefId
                  && (req.Status == LeaveRequestStatus.Submitted || req.Status == LeaveRequestStatus.Approved)
                  && day.LeaveDate >= dateRange.StartDate
                  && day.LeaveDate <= dateRange.EndDate
                  && day.WasCounted
            select new { req.Id, req.RequestNo, req.Status, day.LeaveDate, day.Portion };

        if (excludeLeaveRequestId.HasValue)
        {
            LeaveRequestId excluded = excludeLeaveRequestId.Value;
            query = query.Where(x => x.Id != excluded);
        }

        var rows = await query.ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows
            .Select(x => new ExistingLeaveDayConflictCandidate(x.RequestNo, x.Status, x.LeaveDate, x.Portion))
            .ToList();
    }

    private static EmployeeRefId ParseEmployeeRefId(string employeeRefId)
    {
        if (!EmployeeRefId.TryFrom(employeeRefId, out EmployeeRefId parsed))
        {
            throw new CustomException("EmployeeRefId is required.", [], HttpStatusCode.BadRequest);
        }

        return parsed;
    }

    private static LeaveTypeId ParseLeaveTypeId(Guid leaveTypeId)
    {
        if (!LeaveTypeId.TryFrom(leaveTypeId, out LeaveTypeId parsed))
        {
            throw new NotFoundException($"Leave type '{leaveTypeId}' was not found.");
        }

        return parsed;
    }

    private static LeaveDateRange ParseDateRange(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new CustomException("End date cannot be earlier than start date.", [], HttpStatusCode.BadRequest);
        }

        return LeaveDateRange.Create(startDate, endDate);
    }

    private static LeaveCalculationResultDto MapToDto(LeaveScheduleEvaluationResult result) => new(
        result.EmployeeRefId.Value,
        result.LeaveTypeRefId.Value,
        result.PolicyYear.Value,
        result.DateRange.StartDate,
        result.DateRange.EndDate,
        result.Portion.Key,
        result.UnitType.Key,
        result.TotalUnits.Value,
        result.AvailableBalance,
        result.HasSufficientBalance,
        result.HasOverlap,
        result.Days.Select(d => new LeaveCalculationDayDto(
            d.LeaveDate,
            d.Portion.Key,
            d.DeductedUnits.Value,
            d.ResolvedDayType,
            d.ShiftDefinitionRefId?.Value,
            d.WasCounted)).ToList(),
        result.AllValidationErrors);

    private sealed record CalculationContext(
        LeaveType LeaveType,
        bool BlockOnUnscheduledDay,
        decimal AvailableBalance);
}
