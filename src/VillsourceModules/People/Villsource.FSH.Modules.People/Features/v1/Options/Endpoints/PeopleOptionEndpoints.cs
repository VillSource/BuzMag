using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.v1.Options;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Endpoints;

public static class PeopleOptionEndpoints
{
    public static IEndpointRouteBuilder MapPeopleOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var enums = app.MapGroup("/enum").RequireAuthorization();

        enums.MapGet("/worker-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkerTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleWorkerTypeEnumOptions");

        enums.MapGet("/engagement-categories", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetEngagementCategoryEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleEngagementCategoryEnumOptions");

        enums.MapGet("/work-relationship-statuses", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkRelationshipStatusEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleWorkRelationshipStatusEnumOptions");

        enums.MapGet("/position-assignment-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetPositionAssignmentTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeoplePositionAssignmentTypeEnumOptions");

        enums.MapGet("/identification-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetIdentificationTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleIdentificationTypeEnumOptions");

        enums.MapGet("/genders", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetGenderEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleGenderEnumOptions");

        enums.MapGet("/termination-categories", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetTerminationCategoryEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleTerminationCategoryEnumOptions");

        enums.MapGet("/workforce-action-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkforceActionTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleWorkforceActionTypeEnumOptions");

        var lookups = app.MapGroup("/lookup").RequireAuthorization();

        lookups.MapGet("/persons", async ([AsParameters] GetPersonLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("GetPeoplePersonLookupOptions");

        lookups.MapGet("/workers", async ([AsParameters] GetWorkerLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.View)
            .WithName("GetPeopleWorkerLookupOptions");

        return app;
    }
}
