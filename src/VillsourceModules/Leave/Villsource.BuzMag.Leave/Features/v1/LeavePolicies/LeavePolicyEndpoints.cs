using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.Authorization;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public static class LeavePolicyEndpoints
{
    public static IEndpointRouteBuilder MapLeavePolicyEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        RouteGroupBuilder group = app.MapGroup("/policies")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        MapPolicyReadEndpoints(group);
        MapPolicyMutationEndpoints(group);
        MapPolicyLifecycleEndpoints(group);

        return app;
    }

    private static void MapPolicyReadEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/", async (
                [AsParameters] SearchLeavePoliciesQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeavePolicies.View)
            .WithName("SearchLeavePolicies")
            .WithSummary("Search leave policies")
            .Produces<PagedResponse<LeavePolicyDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLeavePolicyByRefIdQuery(refId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeavePolicies.View)
            .WithName("GetLeavePolicyByRefId")
            .WithSummary("Get leave policy by reference ID")
            .Produces<LeavePolicyDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapPolicyMutationEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/", async (
                [FromBody] CreateLeavePolicyCommand command, ISender mediator, CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetLeavePolicyByRefId", new { refId }, refId);
            })
            .RequirePermission(LeavePermissions.LeavePolicies.Create)
            .WithName("CreateLeavePolicy")
            .WithSummary("Create a leave policy")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async (
                string refId, [FromBody] UpdateLeavePolicyRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(
                    new UpdateLeavePolicyCommand(
                        refId,
                        request.Name,
                        request.AccrualType,
                        request.MaxCarryOverDays,
                        request.CarryOverExpiryMonths,
                        request.BlockOnUnscheduledDay),
                    cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeavePolicies.Update)
            .WithName("UpdateLeavePolicy")
            .WithSummary("Update a leave policy")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}/rules", async (
                string refId, [FromBody] ReplaceEntitlementRulesRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ReplaceEntitlementRulesCommand(refId, request.Rules), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeavePolicies.Update)
            .WithName("ReplaceLeaveEntitlementRules")
            .WithSummary("Replace entitlement rules for a leave policy")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapPolicyLifecycleEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/{refId}/activate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new ActivateLeavePolicyCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeavePolicies.Update)
            .WithName("ActivateLeavePolicy")
            .WithSummary("Activate a leave policy")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/{refId}/deactivate", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeactivateLeavePolicyCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeavePolicies.Update)
            .WithName("DeactivateLeavePolicy")
            .WithSummary("Deactivate a leave policy")
            .Produces(StatusCodes.Status204NoContent);

        group.MapDelete("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteLeavePolicyCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.LeavePolicies.Delete)
            .WithName("DeleteLeavePolicy")
            .WithSummary("Soft-delete a leave policy")
            .Produces(StatusCodes.Status204NoContent);
    }
}
