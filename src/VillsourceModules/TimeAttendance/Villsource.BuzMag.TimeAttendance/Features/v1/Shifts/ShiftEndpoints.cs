using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.Authorization;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Shifts;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.Shifts;

public static class ShiftEndpoints
{
    public static IEndpointRouteBuilder MapShiftEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/shifts")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchShiftDefinitionsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Shifts.View)
            .WithName("SearchShiftDefinitions")
            .WithSummary("Search shift definitions")
            .Produces<PagedResponse<ShiftDefinitionDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetShiftDefinitionByRefIdQuery(refId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Shifts.View)
            .WithName("GetShiftDefinitionByRefId")
            .WithSummary("Get shift definition by reference ID")
            .Produces<ShiftDefinitionDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
                [FromBody] CreateShiftDefinitionCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetShiftDefinitionByRefId", new { refId }, refId);
            })
            .RequirePermission(TimeAttendancePermissions.Shifts.Create)
            .WithName("CreateShiftDefinition")
            .WithSummary("Create a shift definition")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async (
                string refId,
                [FromBody] UpdateShiftDefinitionRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateShiftDefinitionCommand(
                    refId,
                    request.Name,
                    request.StartTime,
                    request.EndTime,
                    request.BreakMinutes,
                    request.ExpectedWorkMinutes,
                    request.CrossesMidnight,
                    request.FirstHalfEndTime,
                    request.SecondHalfStartTime,
                    request.ColorHex);
                await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Shifts.Update)
            .WithName("UpdateShiftDefinition")
            .WithSummary("Update a shift definition")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{refId}/activate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ActivateShiftDefinitionCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Shifts.Update)
            .WithName("ActivateShiftDefinition")
            .WithSummary("Activate a shift definition")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/{refId}/deactivate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeactivateShiftDefinitionCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Shifts.Update)
            .WithName("DeactivateShiftDefinition")
            .WithSummary("Deactivate a shift definition")
            .Produces(StatusCodes.Status204NoContent);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteShiftDefinitionCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Shifts.Delete)
            .WithName("DeleteShiftDefinition")
            .WithSummary("Soft-delete a shift definition")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }
}
