using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.Organization.Constants;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Endpoints;

public static class OrganizationLookupOptionEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationLookupOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/lookup")
            .WithTags(ApiTags.LookupOption)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/organization-unit-types", async (
                [AsParameters] GetOrganizationUnitTypeLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupOrgUnitTypes")
            .WithSummary("List paginated organization unit type options")
            .WithDescription("Retrieves paginated unified option items for organization unit types with optional keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/job-grades", async (
                [AsParameters] GetJobGradeLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupJobGrades")
            .WithSummary("List paginated job grade options")
            .WithDescription("Retrieves paginated unified option items for job grades with optional keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/job-families", async (
                [AsParameters] GetJobFamilyLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupJobFamilies")
            .WithSummary("List paginated job family options")
            .WithDescription("Retrieves paginated unified option items for job families with optional keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/document-types", async (
                [AsParameters] GetDocumentTypeLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupDocumentTypes")
            .WithSummary("List paginated document type options")
            .WithDescription("Retrieves paginated unified option items for document types with optional keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/positions", async (
                [AsParameters] GetPositionLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupPositions")
            .WithSummary("List paginated position options")
            .WithDescription("Retrieves paginated unified option items for positions with optional organization unit filter and keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/jobs", async (
                [AsParameters] GetJobLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupJobs")
            .WithSummary("List paginated job options")
            .WithDescription("Retrieves paginated unified option items for jobs with optional job family, job grade filters, and keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/cost-centers", async (
                [AsParameters] GetCostCenterLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupCostCenters")
            .WithSummary("List paginated cost center options")
            .WithDescription("Retrieves paginated unified option items for cost centers with optional legal entity, function type filters, and keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/organization-units", async (
                [AsParameters] GetOrganizationUnitLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupOrgUnits")
            .WithSummary("List paginated organization unit options")
            .WithDescription("Retrieves paginated unified option items for organization units with optional legal entity filter and keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/legal-entities", async (
                [AsParameters] GetLegalEntityLookupOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("LookupLegalEntities")
            .WithSummary("List paginated legal entity options")
            .WithDescription("Retrieves paginated unified option items for legal entities with optional keyword search.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
