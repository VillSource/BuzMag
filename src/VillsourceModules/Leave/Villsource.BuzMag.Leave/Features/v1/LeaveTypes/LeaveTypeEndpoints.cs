using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.Authorization;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public static class LeaveTypeEndpoints
{
    public static IEndpointRouteBuilder MapLeaveTypeEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        RouteGroupBuilder group = app.MapGroup("/types")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        MapLeaveTypeReadEndpoints(group);
        MapLeaveTypeMutationEndpoints(group);
        MapLeaveTypeLifecycleEndpoints(group);

        return app;
    }

    private static void MapLeaveTypeReadEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/", async (
                [AsParameters] SearchLeaveTypesQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeaveTypes.View)
            .WithName("SearchLeaveTypes")
            .WithSummary("Search leave types")
            .Produces<PagedResponse<LeaveTypeDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLeaveTypeByRefIdQuery(refId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeaveTypes.View)
            .WithName("GetLeaveTypeByRefId")
            .WithSummary("Get leave type by reference ID")
            .Produces<LeaveTypeDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapLeaveTypeMutationEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/", async (
                [FromBody] CreateLeaveTypeCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetLeaveTypeByRefId", new { refId }, refId);
            })
            .RequirePermission(LeavePermissions.LeaveTypes.Create)
            .WithName("CreateLeaveType")
            .WithSummary("Create a leave type")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async (
                string refId,
                [FromBody] UpdateLeaveTypeRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                UpdateLeaveTypeCommand command = new(
                    refId,
                    request.Name,
                    request.InternationalName,
                    request.IsPaid,
                    request.AllowFullDay,
                    request.AllowHalfDay,
                    request.AllowHour,
                    request.CountWeeklyOffAsLeave,
                    request.CountPublicHolidayAsLeave,
                    request.RequiresAttachment,
                    request.AllowNegativeBalance,
                    request.IsCompOff);
                await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeaveTypes.Update)
            .WithName("UpdateLeaveType")
            .WithSummary("Update a leave type")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapLeaveTypeLifecycleEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/{refId}/activate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ActivateLeaveTypeCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeaveTypes.Update)
            .WithName("ActivateLeaveType")
            .WithSummary("Activate a leave type")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/{refId}/deactivate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeactivateLeaveTypeCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeaveTypes.Update)
            .WithName("DeactivateLeaveType")
            .WithSummary("Deactivate a leave type")
            .Produces(StatusCodes.Status204NoContent);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteLeaveTypeCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeaveTypes.Delete)
            .WithName("DeleteLeaveType")
            .WithSummary("Soft-delete a leave type")
            .Produces(StatusCodes.Status204NoContent);
    }
}
