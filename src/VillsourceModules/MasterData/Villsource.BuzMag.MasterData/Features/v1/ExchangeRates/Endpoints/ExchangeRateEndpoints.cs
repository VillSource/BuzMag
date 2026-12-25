using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using FSH.Framework.Web.Idempotency;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Dtos.ExchangeRates;
using Villsource.BuzMag.MasterData.Contracts.v1.ExchangeRates;

namespace Villsource.BuzMag.MasterData.Features.v1.ExchangeRates.Endpoints;

public sealed record UpdateExchangeRateRequest(
    decimal Rate,
    int UnitMultiplier = 1,
    DateOnly? ExpiryDate = null,
    string? Source = null);

public static class ExchangeRateEndpoints
{
    public static IEndpointRouteBuilder MapExchangeRateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/exchange-rates").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchExchangeRatesQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.View)
            .WithName("SearchExchangeRates")
            .WithSummary("Search exchange rates")
            .WithDescription("Searches and paginates currency exchange rates with optional base/target currency, rate type, date range, and active status filters.")
            .Produces<PagedResponse<ExchangeRateDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/effective", async (
                [Description("Source base currency ISO code (e.g. USD).")] string baseCurrencyCode,
                [Description("Target currency ISO code (e.g. THB).")] string targetCurrencyCode,
                [Description("Date to evaluate the effective exchange rate (YYYY-MM-DD).")] DateOnly asOfDate,
                [Description("Optional rate type key (defaults to SPOT).")] string? rateType,
                ISender m,
                CancellationToken ct) =>
                Results.Ok(await m.Send(new GetEffectiveExchangeRateQuery(baseCurrencyCode, targetCurrencyCode, asOfDate, rateType), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.View)
            .WithName("GetEffectiveExchangeRate")
            .WithSummary("Get effective exchange rate")
            .WithDescription("Returns the latest active exchange rate effective on or before the specified date.")
            .Produces<ExchangeRateDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/convert", async (
                [Description("Amount to convert.")] decimal amount,
                [Description("Source currency ISO code.")] string fromCurrencyCode,
                [Description("Target currency ISO code.")] string toCurrencyCode,
                [Description("Valuation date (YYYY-MM-DD).")] DateOnly asOfDate,
                [Description("Optional rate type key (defaults to SPOT).")] string? rateType,
                ISender m,
                CancellationToken ct) =>
                Results.Ok(await m.Send(new ConvertCurrencyQuery(amount, fromCurrencyCode, toCurrencyCode, asOfDate, rateType), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.View)
            .WithName("ConvertCurrency")
            .WithSummary("Convert currency amount")
            .WithDescription("Converts a monetary amount using direct rate lookup with automatic inverse-rate and base-currency triangulation fallback, plus target currency rounding.")
            .Produces<CurrencyConversionResultDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{refId}", async (
                [Description("Unique reference ID of the exchange rate.")] string refId,
                ISender m,
                CancellationToken ct) => Results.Ok(await m.Send(new GetExchangeRateByRefIdQuery(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.View)
            .WithName("GetExchangeRate")
            .WithSummary("Get exchange rate by reference ID")
            .WithDescription("Retrieves a single exchange rate entry by its reference ID.")
            .Produces<ExchangeRateDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async ([FromBody] CreateExchangeRateCommand cmd, ISender m, CancellationToken ct) =>
            {
                var refId = await m.Send(cmd, ct).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetExchangeRate", new { refId }, refId);
            })
            .RequirePermission(MasterDataPermissions.ExchangeRates.Create)
            .WithIdempotency()
            .WithName("CreateExchangeRate")
            .WithSummary("Create an exchange rate")
            .WithDescription("Creates a new dated exchange rate between two distinct currencies and returns its reference ID.")
            .Accepts<CreateExchangeRateCommand>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/bulk", async ([FromBody] BulkUpsertExchangeRatesCommand cmd, ISender m, CancellationToken ct) => Results.Ok(await m.Send(cmd, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.Create)
            .WithIdempotency()
            .WithName("BulkUpsertExchangeRates")
            .WithSummary("Bulk upsert exchange rates")
            .WithDescription("Inserts or updates a batch of daily exchange rates in a single batched database round-trip and returns the number of processed entries.")
            .Accepts<BulkUpsertExchangeRatesCommand>("application/json")
            .Produces<int>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}", async (
                [Description("Unique reference ID of the exchange rate.")] string refId,
                [FromBody] UpdateExchangeRateRequest request,
                ISender m,
                CancellationToken ct) =>
                Results.Ok(await m.Send(new UpdateExchangeRateCommand(refId, request.Rate, request.UnitMultiplier, request.ExpiryDate, request.Source), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.Update)
            .WithName("UpdateExchangeRate")
            .WithSummary("Update an exchange rate")
            .WithDescription("Updates rate value, unit multiplier, expiry date, or source metadata on an existing exchange rate.")
            .Accepts<UpdateExchangeRateRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/activate", async (
                [Description("Unique reference ID of the exchange rate.")] string refId,
                ISender m,
                CancellationToken ct) => Results.Ok(await m.Send(new ActivateExchangeRateCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.Activate)
            .WithName("ActivateExchangeRate")
            .WithSummary("Activate an exchange rate")
            .WithDescription("Marks an inactive exchange rate as active.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/deactivate", async (
                [Description("Unique reference ID of the exchange rate.")] string refId,
                ISender m,
                CancellationToken ct) => Results.Ok(await m.Send(new DeactivateExchangeRateCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.Activate)
            .WithName("DeactivateExchangeRate")
            .WithSummary("Deactivate an exchange rate")
            .WithDescription("Marks an active exchange rate as inactive.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}", async (
                [Description("Unique reference ID of the exchange rate.")] string refId,
                ISender m,
                CancellationToken ct) => Results.Ok(await m.Send(new DeleteExchangeRateCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.ExchangeRates.Delete)
            .WithName("DeleteExchangeRate")
            .WithSummary("Soft-delete an exchange rate")
            .WithDescription("Soft-deletes an exchange rate record.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
