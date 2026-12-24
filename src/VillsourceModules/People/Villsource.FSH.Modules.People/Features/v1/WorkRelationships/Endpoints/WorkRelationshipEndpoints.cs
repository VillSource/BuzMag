using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.Persons.Endpoints;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Endpoints;

public static class WorkRelationshipEndpoints
{
    public static IEndpointRouteBuilder MapWorkRelationshipEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/work-relationships")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchWorkRelationshipsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.View)
            .WithName("SearchWorkRelationships")
            .WithSummary("Search per-company work relationships (supports asOfUtc point-in-time status and seat filtering)")
            .Produces<PagedResponse<WorkRelationshipSummaryDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{workRelationshipRefId}", async (
                string workRelationshipRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkRelationshipByRefIdQuery(workRelationshipRefId, asOfUtc), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.View)
            .WithName("GetWorkRelationshipByRefId")
            .WithSummary("Get work relationship detail and status periods")
            .Produces<WorkRelationshipDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-person/{personRefId}", async (
                string personRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkRelationshipsByPersonQuery(personRefId, asOfUtc), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.View)
            .WithName("GetWorkRelationshipsByPerson")
            .WithSummary("List all current and historical work relationships across legal entities for a person")
            .Produces<IReadOnlyList<WorkRelationshipSummaryDto>>(StatusCodes.Status200OK);

        group.MapPost("/hire", async (
                [FromBody] HireWorkerCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetWorkRelationshipByRefId", new { workRelationshipRefId = refId }, refId);
            })
            .RequirePermission(PeoplePermissions.WorkRelationships.Hire)
            .WithName("HireWorker")
            .WithSummary("Hire a person into a legal entity (with optional atomic primary seat and cost split)")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{workRelationshipRefId}/rehire", async (
                string workRelationshipRefId,
                [FromBody] RehireBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToRehireCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Hire)
            .WithName("RehireWorker")
            .WithSummary("Rehire a terminated work relationship while preserving OriginalHireDate")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPut("/{workRelationshipRefId}/terms", async (
                string workRelationshipRefId,
                [FromBody] UpdateTermsBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToUpdateTermsCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Update)
            .WithName("UpdateWorkRelationshipTerms")
            .WithSummary("Update non-financial engagement terms and category")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/confirm-probation", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToConfirmProbationCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ConfirmWorkerProbation")
            .WithSummary("Confirm probation completion")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/extend-probation", async (
                string workRelationshipRefId,
                [FromBody] ExtendProbationBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToExtendProbationCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ExtendWorkerProbation")
            .WithSummary("Extend probation end date")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/leave-of-absence", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToStartLeaveCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("StartWorkerLeaveOfAbsence")
            .WithSummary("Place worker on Leave of Absence")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/return-from-leave", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToReturnFromLeaveCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ReturnWorkerFromLeave")
            .WithSummary("Return worker from Leave of Absence")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/suspend", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToSuspendCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("SuspendWorker")
            .WithSummary("Suspend a work relationship")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/reinstate", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToReinstateCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ReinstateWorker")
            .WithSummary("Reinstate a suspended work relationship")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/terminate", async (
                string workRelationshipRefId,
                [FromBody] TerminateBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToTerminateCommand(workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Terminate)
            .WithName("TerminateWorker")
            .WithSummary("Terminate a work relationship and close open seat assignments and cost schedules")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/cancel-pre-hire", async (
                string workRelationshipRefId,
                [FromBody] ReasonOnlyRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new CancelPreHireCommand(workRelationshipRefId, body.Reason), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Terminate)
            .WithName("CancelPreHire")
            .WithSummary("Cancel a future-dated pre-hire before onboarding starts")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
