using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships;

public sealed record EffectiveTransitionBody(
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null);

public sealed record ExtendProbationBody(
    DateTimeOffset NewProbationEndDateUtc,
    string? Reason = null,
    string? ApprovedByUserId = null);

public sealed record RehireBody(
    string EngagementCategory,
    DateTimeOffset RehireDateUtc,
    bool HasProbation = false,
    DateTimeOffset? ProbationEndDateUtc = null,
    DateTimeOffset? ExpectedEndDateUtc = null,
    int? NoticePeriodDays = null,
    InitialPositionSeedInput? InitialPrimaryPosition = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null);

public sealed record UpdateTermsBody(
    string EngagementCategory,
    DateTimeOffset EffectiveDateUtc,
    DateTimeOffset? ExpectedEndDateUtc = null,
    int? NoticePeriodDays = null,
    string? AgencyVendorRefId = null,
    bool? IsPrimaryRelationship = null,
    string? Reason = null);

public sealed record TerminateBody(
    DateTimeOffset TerminationDateUtc,
    string TerminationCategory,
    string? Reason = null,
    bool IsEligibleForRehire = true,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null);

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
                Results.Ok(await mediator.Send(
                    new RehireWorkerCommand(
                        workRelationshipRefId, body.EngagementCategory, body.RehireDateUtc,
                        body.HasProbation, body.ProbationEndDateUtc, body.ExpectedEndDateUtc,
                        body.NoticePeriodDays, body.InitialPrimaryPosition, body.Reason,
                        body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Hire)
            .WithName("RehireWorker")
            .WithSummary("Rehire a terminated work relationship while preserving OriginalHireDate")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPut("/{workRelationshipRefId}/terms", async (
                string workRelationshipRefId,
                [FromBody] UpdateTermsBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new UpdateWorkRelationshipTermsCommand(
                        workRelationshipRefId, body.EngagementCategory, body.EffectiveDateUtc,
                        body.ExpectedEndDateUtc, body.NoticePeriodDays, body.AgencyVendorRefId,
                        body.IsPrimaryRelationship, body.Reason),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Update)
            .WithName("UpdateWorkRelationshipTerms")
            .WithSummary("Update non-financial engagement terms and category")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/confirm-probation", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ConfirmProbationCommand(workRelationshipRefId, body.EffectiveDateUtc, body.Reason, body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ConfirmWorkerProbation")
            .WithSummary("Confirm probation completion")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/extend-probation", async (
                string workRelationshipRefId,
                [FromBody] ExtendProbationBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ExtendProbationCommand(workRelationshipRefId, body.NewProbationEndDateUtc, body.Reason, ApprovedByUserId: body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ExtendWorkerProbation")
            .WithSummary("Extend probation end date")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/leave-of-absence", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new StartLeaveOfAbsenceCommand(workRelationshipRefId, body.EffectiveDateUtc, body.Reason, body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("StartWorkerLeaveOfAbsence")
            .WithSummary("Place worker on Leave of Absence")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/return-from-leave", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ReturnFromLeaveCommand(workRelationshipRefId, body.EffectiveDateUtc, body.Reason, body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ReturnWorkerFromLeave")
            .WithSummary("Return worker from Leave of Absence")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/suspend", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new SuspendWorkerCommand(workRelationshipRefId, body.EffectiveDateUtc, body.Reason, body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("SuspendWorker")
            .WithSummary("Suspend a work relationship")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/reinstate", async (
                string workRelationshipRefId,
                [FromBody] EffectiveTransitionBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ReinstateWorkerCommand(workRelationshipRefId, body.EffectiveDateUtc, body.Reason, body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.TransitionStatus)
            .WithName("ReinstateWorker")
            .WithSummary("Reinstate a suspended work relationship")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/terminate", async (
                string workRelationshipRefId,
                [FromBody] TerminateBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new TerminateWorkerCommand(
                        workRelationshipRefId, body.TerminationDateUtc, body.TerminationCategory,
                        body.Reason, body.IsEligibleForRehire, body.SourceChannel, body.SourceDocumentRef, body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.Terminate)
            .WithName("TerminateWorker")
            .WithSummary("Terminate a work relationship and close open seat assignments and cost schedules")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{workRelationshipRefId}/cancel-pre-hire", async (
                string workRelationshipRefId,
                [FromBody] Persons.ReasonOnlyRequest body,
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
