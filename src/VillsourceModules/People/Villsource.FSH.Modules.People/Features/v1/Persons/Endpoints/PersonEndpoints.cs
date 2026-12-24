using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Endpoints;

public static class PersonEndpoints
{
    public static IEndpointRouteBuilder MapPersonEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/persons")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchPersonsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("SearchPersons")
            .WithSummary("Search workforce people directory")
            .Produces<PagedResponse<PersonSummaryDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{personRefId}", async (
                string personRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetPersonByRefIdQuery(personRefId, asOfUtc, IncludeSensitive: false), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("GetPersonByRefId")
            .WithSummary("Get person profile by reference ID (supports asOfUtc legal name lookback)")
            .Produces<PersonDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{personRefId}/sensitive", async (
                string personRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetPersonByRefIdQuery(personRefId, asOfUtc, IncludeSensitive: true), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.SensitiveProfile.View)
            .WithName("GetPersonWithSensitiveProfile")
            .WithSummary("Get person profile including PDPA-protected sensitive demographics, IDs, and emergency contacts")
            .Produces<PersonDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-user/{userId}", async (
                string userId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetPersonByUserIdQuery(userId, asOfUtc, IncludeSensitive: false), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("GetPersonByUserId")
            .WithSummary("Get person profile bound to an Identity user ID")
            .Produces<PersonDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{personRefId}/name-history", async (
                string personRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetPersonNameHistoryQuery(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("GetPersonNameHistory")
            .WithSummary("List effective-dated legal name slices for a person")
            .Produces<IReadOnlyList<PersonNameSliceDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
                [FromBody] CreatePersonCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetPersonByRefId", new { personRefId = refId }, refId);
            })
            .RequirePermission(PeoplePermissions.Persons.Create)
            .WithName("CreatePerson")
            .WithSummary("Create a workforce person profile")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{personRefId}/contact-profile", async (
                string personRefId,
                [FromBody] UpdatePersonContactRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.Update)
            .WithName("UpdatePersonContactProfile")
            .WithSummary("Update person contact directory attributes")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{personRefId}/legal-name-changes", async (
                string personRefId,
                [FromBody] ChangePersonLegalNameRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.Update)
            .WithName("ChangePersonLegalName")
            .WithSummary("Record an effective-dated legal name change")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPut("/{personRefId}/sensitive-profile", async (
                string personRefId,
                [FromBody] UpdatePersonSensitiveRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.SensitiveProfile.Manage)
            .WithName("UpdatePersonSensitiveProfile")
            .WithSummary("Update sensitive demographics and personal contact/address")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{personRefId}/identifications", async (
                string personRefId,
                [FromBody] UpsertIdentificationRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.SensitiveProfile.Manage)
            .WithName("UpsertPersonIdentification")
            .WithSummary("Add or update an official identification or license document")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapDelete("/{personRefId}/identifications/{identificationRefId}", async (
                string personRefId,
                string identificationRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new RemovePersonIdentificationCommand(personRefId, identificationRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.SensitiveProfile.Manage)
            .WithName("RemovePersonIdentification")
            .WithSummary("Remove an identification document from a person")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{personRefId}/emergency-contacts", async (
                string personRefId,
                [FromBody] UpsertEmergencyContactRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.SensitiveProfile.Manage)
            .WithName("UpsertPersonEmergencyContact")
            .WithSummary("Add or update an emergency contact")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapDelete("/{personRefId}/emergency-contacts/{emergencyContactRefId}", async (
                string personRefId,
                string emergencyContactRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new RemoveEmergencyContactCommand(personRefId, emergencyContactRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.SensitiveProfile.Manage)
            .WithName("RemovePersonEmergencyContact")
            .WithSummary("Remove an emergency contact")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPatch("/{personRefId}/bind-user", async (
                string personRefId,
                [FromBody] BindUserRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(body.ToCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.BindUser)
            .WithName("BindPersonUser")
            .WithSummary("Bind an Identity UserId to a person")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPatch("/{personRefId}/unbind-user", async (
                string personRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new UnbindPersonUserCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.BindUser)
            .WithName("UnbindPersonUser")
            .WithSummary("Unbind Identity UserId from a person")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPatch("/{personRefId}/activate", async (
                string personRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ActivatePersonCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.Activate)
            .WithName("ActivatePerson")
            .WithSummary("Activate a person profile")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPatch("/{personRefId}/deactivate", async (
                string personRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new DeactivatePersonCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.Activate)
            .WithName("DeactivatePerson")
            .WithSummary("Deactivate a person profile")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapDelete("/{personRefId}", async (
                string personRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new DeletePersonCommand(personRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.Delete)
            .WithName("DeletePerson")
            .WithSummary("Soft-delete a person profile")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
