using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.v1.DocumentTypes;

namespace Villsource.BuzMag.MasterData.Features.v1.DocumentTypes.Endpoints;

public static class DocumentTypeEndpoints
{
    public static IEndpointRouteBuilder MapDocumentTypeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/document-types")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [Description("Optional module name filter (e.g. Finance, Sales, People).")] string? moduleName,
                [Description("Optional case-insensitive keyword filter.")] string? keyword,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetMasterDataDocumentTypesQuery(moduleName, keyword), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.DocumentTypes.View)
            .WithName("GetDocumentTypes")
            .WithSummary("List registered document types")
            .WithDescription("Retrieves read-only business document types registered across modules via IDocumentTypeProvider / IDocumentTypeRegistry.")
            .Produces<IReadOnlyList<DocumentTypeDto>>(StatusCodes.Status200OK, "application/json");

        return app;
    }
}
