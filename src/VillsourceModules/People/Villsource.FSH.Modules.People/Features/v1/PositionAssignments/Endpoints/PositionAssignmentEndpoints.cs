using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Endpoints;

public static class PositionAssignmentEndpoints
{
    public static IEndpointRouteBuilder MapPositionAssignmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/position-assignments")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/by-work-relationship/{workRelationshipRefId}", async (
                string workRelationshipRefId,
                bool? activeOnly,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetWorkerPositionAssignmentsQuery(workRelationshipRefId, activeOnly ?? false, asOfUtc),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.View)
            .WithName("GetWorkerPositionAssignments")
            .WithSummary("Get effective-dated position assignment history for a work relationship")
            .Produces<IReadOnlyList<PositionAssignmentDto>>(StatusCodes.Status200OK);

        group.MapGet("/by-position/{positionRefId}/incumbents", async (
                string positionRefId,
                bool? includeActing,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetPositionIncumbentsQuery(positionRefId, includeActing ?? false, asOfUtc),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.View)
            .WithName("GetPositionIncumbents")
            .WithSummary("List workers occupying an Organization Position at a given timestamp")
            .Produces<IReadOnlyList<PositionIncumbentWorkerDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
                [FromBody] AssignWorkerPositionCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.Assign)
            .WithName("AssignWorkerPosition")
            .WithSummary("Assign a primary, secondary, acting, or secondment seat to a worker")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/transfer-primary", async (
                [FromBody] TransferWorkerPrimaryPositionCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.Assign)
            .WithName("TransferWorkerPrimaryPosition")
            .WithSummary("Atomically transfer or promote a worker to a new primary position")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPut("/{assignmentRefId}", async (
                string assignmentRefId,
                [FromBody] UpdateAssignmentBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(assignmentRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.Update)
            .WithName("UpdatePositionAssignment")
            .WithSummary("Update FTE, work location branch, or validity dates on a position assignment")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{assignmentRefId}/end", async (
                string assignmentRefId,
                [FromBody] EndAssignmentBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(assignmentRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.End)
            .WithName("EndPositionAssignment")
            .WithSummary("End an active or scheduled position assignment")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
