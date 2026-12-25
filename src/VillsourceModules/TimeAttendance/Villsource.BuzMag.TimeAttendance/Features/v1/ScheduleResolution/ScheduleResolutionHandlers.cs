using FluentValidation;
using Mediator;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;
using Villsource.BuzMag.TimeAttendance.Services;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleResolution;

public sealed class ResolveEmployeeScheduleQueryValidator : AbstractValidator<ResolveEmployeeScheduleQuery>
{
    public ResolveEmployeeScheduleQueryValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty();
        RuleFor(x => x.ToDate)
            .GreaterThanOrEqualTo(x => x.FromDate)
            .WithMessage("ToDate must be greater than or equal to FromDate.");
        RuleFor(x => x)
            .Must(x => (x.ToDate.DayNumber - x.FromDate.DayNumber) < EffectiveScheduleResolver.MaxRangeDays)
            .WithMessage($"Date range must not exceed {EffectiveScheduleResolver.MaxRangeDays} days.");
    }
}

public sealed class ResolveEmployeeScheduleQueryHandler(IEffectiveScheduleResolver scheduleResolver)
    : IQueryHandler<ResolveEmployeeScheduleQuery, IReadOnlyList<EffectiveDayScheduleDto>>
{
    public async ValueTask<IReadOnlyList<EffectiveDayScheduleDto>> Handle(
        ResolveEmployeeScheduleQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await scheduleResolver
            .ResolveScheduleAsync(query.EmployeeRefId, query.FromDate, query.ToDate, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetEmployeeHolidayCalendarRefIdQueryHandler(IEffectiveScheduleResolver scheduleResolver)
    : IQueryHandler<GetEmployeeHolidayCalendarRefIdQuery, string?>
{
    public async ValueTask<string?> Handle(
        GetEmployeeHolidayCalendarRefIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await scheduleResolver
            .ResolveHolidayCalendarRefIdAsync(query.EmployeeRefId, query.AsOfDate, cancellationToken)
            .ConfigureAwait(false);
    }
}
