using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Currencies;
using Villsource.BuzMag.MasterData.Contracts.v1.Currencies;

namespace Villsource.BuzMag.MasterData.Features.v1.Currencies.Endpoints;

public static class CurrencyEndpoints
{
    public static IEndpointRouteBuilder MapCurrencyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/currencies")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchCurrenciesQuery query, ISender mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Currencies.View)
            .WithName("SearchCurrencies")
            .WithSummary("Search global ISO currencies")
            .WithDescription("Searches and paginates global ISO 4217 currencies with optional keyword and active status filters.")
            .Produces<PagedResponse<CurrencyDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{code}", async (
                [Description("ISO 4217 currency code (e.g. THB, USD, EUR).")] string code,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetCurrencyByCodeQuery(code), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Currencies.View)
            .WithName("GetCurrency")
            .WithSummary("Get currency by code")
            .WithDescription("Retrieves detailed global currency information by its ISO 4217 code.")
            .Produces<CurrencyDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
