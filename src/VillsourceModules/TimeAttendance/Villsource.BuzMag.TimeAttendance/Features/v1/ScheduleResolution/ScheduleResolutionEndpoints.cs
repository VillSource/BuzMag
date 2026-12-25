using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.Authorization;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleResolution;

public static class ScheduleResolutionEndpoints
{
    public static IEndpointRouteBuilder MapScheduleResolutionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/schedules")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/resolve", async (
                [AsParameters] ResolveEmployeeScheduleQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Schedules.View)
            .WithName("ResolveEmployeeSchedule")
            .WithSummary("Resolve the effective daily work schedule for an employee over a date range")
            .Produces<IReadOnlyList<EffectiveDayScheduleDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/employee-holiday-calendar", async (
                [AsParameters] GetEmployeeHolidayCalendarRefIdQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Schedules.View)
            .WithName("GetEmployeeHolidayCalendarRefId")
            .WithSummary("Resolve the effective holiday calendar reference ID for an employee")
            .Produces<string?>(StatusCodes.Status200OK);

        return app;
    }
}
