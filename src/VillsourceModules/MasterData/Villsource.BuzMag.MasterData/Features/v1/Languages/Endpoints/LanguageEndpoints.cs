using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Languages;
using Villsource.BuzMag.MasterData.Contracts.v1.Languages;

namespace Villsource.BuzMag.MasterData.Features.v1.Languages.Endpoints;

public static class LanguageEndpoints
{
    public static IEndpointRouteBuilder MapLanguageEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/languages")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchLanguagesQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Languages.View)
            .WithName("SearchLanguages")
            .WithSummary("Search global ISO languages")
            .WithDescription("Searches and paginates global ISO 639-1 languages with optional RTL, active status, and keyword filters.")
            .Produces<PagedResponse<LanguageDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{code}", async (
                [Description("ISO 639-1 language code (e.g. en, th, ja).")] string code,
                ISender m,
                CancellationToken ct) =>
                Results.Ok(await m.Send(new GetLanguageByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Languages.View)
            .WithName("GetLanguage")
            .WithSummary("Get language by ISO code")
            .WithDescription("Retrieves a global ISO 639-1 language definition by its 2-letter code.")
            .Produces<LanguageDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
