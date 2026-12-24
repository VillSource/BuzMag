using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Endpoints;

public static class CostAllocationEndpoints
{
    public static IEndpointRouteBuilder MapCostAllocationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/cost-allocations")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/by-work-relationship/{workRelationshipRefId}", async (
                string workRelationshipRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkerCostAllocationHistoryQuery(workRelationshipRefId, asOfUtc), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.View)
            .WithName("GetWorkerCostAllocationHistory")
            .WithSummary("Get effective-dated Cost Center split schedule history for a worker")
            .Produces<IReadOnlyList<CostAllocationScheduleDto>>(StatusCodes.Status200OK);

        group.MapGet("/by-work-relationship/{workRelationshipRefId}/effective", async (
                string workRelationshipRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ResolveEffectiveWorkerCostingQuery(workRelationshipRefId, asOfUtc), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.View)
            .WithName("ResolveEffectiveWorkerCosting")
            .WithSummary("Resolve effective Cost Center percentage distribution at asOfUtc (with automatic primary Position fallback)")
            .Produces<WorkerEffectiveCostingDto>(StatusCodes.Status200OK);

        group.MapPost("/", async (
                [FromBody] ScheduleWorkerCostAllocationCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.Manage)
            .WithName("ScheduleWorkerCostAllocation")
            .WithSummary("Schedule an effective-dated 100% Cost Center split for a worker")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{scheduleRefId}/end", async (
                string scheduleRefId,
                [FromBody] EndCostScheduleBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(scheduleRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.Manage)
            .WithName("EndWorkerCostAllocationSchedule")
            .WithSummary("Close an active or scheduled Cost Center allocation schedule")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
