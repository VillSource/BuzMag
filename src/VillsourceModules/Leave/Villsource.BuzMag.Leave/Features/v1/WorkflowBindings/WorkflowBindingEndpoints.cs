using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.Authorization;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

public static class WorkflowBindingEndpoints
{
    public static IEndpointRouteBuilder MapWorkflowBindingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/workflow-bindings")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        MapBindingReadEndpoints(group);
        MapBindingMutationEndpoints(group);
        MapBindingLifecycleEndpoints(group);

        return app;
    }

    private static void MapBindingReadEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/", async (
                [AsParameters] SearchLeaveWorkflowBindingsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.WorkflowBindings.View)
            .WithName("SearchLeaveWorkflowBindings")
            .WithSummary("Search leave workflow bindings")
            .Produces<PagedResponse<LeaveWorkflowBindingDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLeaveWorkflowBindingByRefIdQuery(refId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.WorkflowBindings.View)
            .WithName("GetLeaveWorkflowBindingByRefId")
            .WithSummary("Get leave workflow binding by reference ID")
            .Produces<LeaveWorkflowBindingDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapBindingMutationEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/", async (
                [FromBody] CreateLeaveWorkflowBindingCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetLeaveWorkflowBindingByRefId", new { refId }, refId);
            })
            .RequirePermission(LeavePermissions.WorkflowBindings.Create)
            .WithName("CreateLeaveWorkflowBinding")
            .WithSummary("Create a leave workflow binding")
            .Produces<string>(StatusCodes.Status201Created);

        group.MapPut("/{refId}", async (
                string refId,
                [FromBody] UpdateLeaveWorkflowBindingRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateLeaveWorkflowBindingCommand(
                    refId,
                    request.TriggerKey,
                    request.LeaveTypeRefId,
                    request.BranchRefId,
                    request.WorkflowDefinitionId,
                    request.Priority);
                await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.WorkflowBindings.Update)
            .WithName("UpdateLeaveWorkflowBinding")
            .WithSummary("Update a leave workflow binding")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapBindingLifecycleEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/{refId}/activate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ActivateLeaveWorkflowBindingCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.WorkflowBindings.Update)
            .WithName("ActivateLeaveWorkflowBinding")
            .WithSummary("Activate a leave workflow binding")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/{refId}/deactivate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeactivateLeaveWorkflowBindingCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.WorkflowBindings.Update)
            .WithName("DeactivateLeaveWorkflowBinding")
            .WithSummary("Deactivate a leave workflow binding")
            .Produces(StatusCodes.Status204NoContent);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteLeaveWorkflowBindingCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.WorkflowBindings.Delete)
            .WithName("DeleteLeaveWorkflowBinding")
            .WithSummary("Soft-delete a leave workflow binding")
            .Produces(StatusCodes.Status204NoContent);
    }
}
