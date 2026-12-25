using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.Authorization;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleTemplates;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleTemplates;

public static class ScheduleTemplateEndpoints
{
    public static IEndpointRouteBuilder MapScheduleTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/schedule-templates")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchWorkScheduleTemplatesQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.View)
            .WithName("SearchWorkScheduleTemplates")
            .WithSummary("Search work schedule templates")
            .Produces<PagedResponse<WorkScheduleTemplateSummaryDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkScheduleTemplateByRefIdQuery(refId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.View)
            .WithName("GetWorkScheduleTemplateByRefId")
            .WithSummary("Get work schedule template by reference ID including pattern days")
            .Produces<WorkScheduleTemplateDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
                [FromBody] CreateWorkScheduleTemplateCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetWorkScheduleTemplateByRefId", new { refId }, refId);
            })
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.Create)
            .WithName("CreateWorkScheduleTemplate")
            .WithSummary("Create a work schedule template")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async (
                string refId,
                [FromBody] UpdateWorkScheduleTemplateRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateWorkScheduleTemplateCommand(
                    refId,
                    request.Name,
                    request.ScheduleMode,
                    request.HolidayBehavior,
                    request.CycleLengthDays);
                await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.Update)
            .WithName("UpdateWorkScheduleTemplate")
            .WithSummary("Update a work schedule template")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}/pattern-days", async (
                string refId,
                [FromBody] ReplaceSchedulePatternDaysRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ReplaceSchedulePatternDaysCommand(refId, request.PatternDays), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.Update)
            .WithName("ReplaceSchedulePatternDays")
            .WithSummary("Replace pattern days for a work schedule template")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{refId}/activate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ActivateWorkScheduleTemplateCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.Update)
            .WithName("ActivateWorkScheduleTemplate")
            .WithSummary("Activate a work schedule template")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/{refId}/deactivate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeactivateWorkScheduleTemplateCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.Update)
            .WithName("DeactivateWorkScheduleTemplate")
            .WithSummary("Deactivate a work schedule template")
            .Produces(StatusCodes.Status204NoContent);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteWorkScheduleTemplateCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(TimeAttendancePermissions.ScheduleTemplates.Delete)
            .WithName("DeleteWorkScheduleTemplate")
            .WithSummary("Soft-delete a work schedule template")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }
}
