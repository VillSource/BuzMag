using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.Organization.Constants;
using Villsource.FSH.Modules.Organization.Contracts.v1.EnumOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Features.v1.EnumOptions.Endpoints;

public static class OrganizationEnumOptionEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEnumOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/enum")
            .WithTags(ApiTags.EnumOption)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/cost-center-function-types", async (
                [AsParameters] GetEnumOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                        new GetCostCenterFunctionTypeEnumOptionsQuery(request.Keyword),
                        cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("EnumCostCenterFunctionTypes")
            .WithSummary("List cost center function type enum options")
            .WithDescription("Retrieves unified option items for CostCenterFunctionType enum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/document-types", async (
                [AsParameters] GetEnumOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                        new GetDocumentTypeEnumOptionsQuery(request.Keyword),
                        cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("EnumDocumentTypes")
            .WithSummary("List document type constant options")
            .WithDescription("Retrieves unified option items for registered DocumentTypeConstants entries.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/job-level-categories", async (
                [AsParameters] GetEnumOptionsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                        new GetJobLevelCategoryEnumOptionsQuery(request.Keyword),
                        cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result);
            })
            .WithName("EnumJobLevelCategories")
            .WithSummary("List job level category enum options")
            .WithDescription("Retrieves unified option items for JobLevelCategory enum values ordered by sort order.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
