using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.Authorization;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Assignments;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.Assignments;

public static class AssignmentEndpoints
{
    public static IEndpointRouteBuilder MapAssignmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/assignments")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/employee/{employeeRefId}", async (
                string employeeRefId,
                DateOnly? fromDate,
                DateOnly? toDate,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetEmployeeScheduleAssignmentsQuery(employeeRefId, fromDate, toDate),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Assignments.View)
            .WithName("GetEmployeeScheduleAssignments")
            .WithSummary("Get schedule assignments for an employee")
            .Produces<IReadOnlyList<EmployeeScheduleAssignmentDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
                [FromBody] AssignEmployeeScheduleCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.Created($"/api/v1/time-attendance/assignments/{refId}", refId);
            })
            .RequirePermission(TimeAttendancePermissions.Assignments.Create)
            .WithName("AssignEmployeeSchedule")
            .WithSummary("Assign a work schedule template to an employee")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async (
                string refId,
                [FromBody] UpdateEmployeeScheduleAssignmentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateEmployeeScheduleAssignmentCommand(
                    refId,
                    request.WorkScheduleTemplateRefId,
                    request.EffectiveFrom,
                    request.EffectiveTo,
                    request.CycleAnchorDate,
                    request.HolidayCalendarOverrideRefId);
                await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Assignments.Update)
            .WithName("UpdateEmployeeScheduleAssignment")
            .WithSummary("Update an employee schedule assignment")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteEmployeeScheduleAssignmentCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Assignments.Delete)
            .WithName("DeleteEmployeeScheduleAssignment")
            .WithSummary("Soft-delete an employee schedule assignment")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }
}
