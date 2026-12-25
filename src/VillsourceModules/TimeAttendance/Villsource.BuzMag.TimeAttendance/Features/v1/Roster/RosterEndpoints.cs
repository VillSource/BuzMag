using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.Authorization;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Roster;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.Roster;

public static class RosterEndpoints
{
    public static IEndpointRouteBuilder MapRosterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/roster")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/employee/{employeeRefId}", async (
                string employeeRefId,
                DateOnly fromDate,
                DateOnly toDate,
                bool? publishedOnly,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetEmployeeRosterRangeQuery(employeeRefId, fromDate, toDate, publishedOnly),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Roster.View)
            .WithName("GetEmployeeRosterRange")
            .WithSummary("Get shift roster entries for an employee over a date range")
            .Produces<IReadOnlyList<ShiftRosterEntryDto>>(StatusCodes.Status200OK);

        group.MapPut("/", async (
                [FromBody] UpsertShiftRosterEntryCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Roster.Update)
            .WithName("UpsertShiftRosterEntry")
            .WithSummary("Create or update a shift roster entry for an employee and date")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{refId}/publish", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new PublishShiftRosterEntryCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Roster.Publish)
            .WithName("PublishShiftRosterEntry")
            .WithSummary("Publish a draft shift roster entry")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/publish-bulk", async (
                [FromBody] BulkPublishRosterEntriesCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.Roster.Publish)
            .WithName("BulkPublishRosterEntries")
            .WithSummary("Bulk publish draft roster entries over a date range")
            .Produces<int>(StatusCodes.Status200OK);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteShiftRosterEntryCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.Roster.Delete)
            .WithName("DeleteShiftRosterEntry")
            .WithSummary("Soft-delete a shift roster entry")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }
}
