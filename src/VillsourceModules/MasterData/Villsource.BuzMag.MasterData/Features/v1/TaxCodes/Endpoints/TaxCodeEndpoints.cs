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
using Villsource.BuzMag.MasterData.Contracts.Dtos.TaxCodes;
using Villsource.BuzMag.MasterData.Contracts.v1.TaxCodes;

namespace Villsource.BuzMag.MasterData.Features.v1.TaxCodes.Endpoints;

public sealed record UpdateTaxCodeRequest(
    string Name,
    string InternationalName,
    string TaxType,
    decimal Rate,
    bool IsInclusive = false,
    bool IsRecoverable = true,
    string RoundingMode = "HALF_UP",
    DateOnly? EffectiveFrom = null,
    DateOnly? EffectiveTo = null,
    string? SalesGlAccountCode = null,
    string? PurchaseGlAccountCode = null,
    int SortOrder = 0);

public static class TaxCodeEndpoints
{
    public static IEndpointRouteBuilder MapTaxCodeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/tax-codes").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchTaxCodesQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.View).WithName("SearchTaxCodes")
            .WithSummary("Search tax codes").WithDescription("Searches and paginates tax codes (VAT, GST, WHT, SBT, Exempt) with optional tax type, inclusive, keyword, and active status filters.")
            .Produces<PagedResponse<TaxCodeDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapPost("/calculate", async ([FromBody] CalculateTaxQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.View).WithName("CalculateTax")
            .WithSummary("Calculate tax breakdown").WithDescription("Calculates net, tax, and gross amounts for the specified tax code and amount (supports inclusive/exclusive override).")
            .Accepts<CalculateTaxQuery>("application/json").Produces<TaxCalculationResultDto>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/{code}", async ([Description("Unique code of the tax code (e.g. VAT7, WHT3).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetTaxCodeByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.View).WithName("GetTaxCode")
            .WithSummary("Get tax code by code").WithDescription("Retrieves detailed tax code settings including rate, rounding mode, recoverability, and GL account hooks.")
            .Produces<TaxCodeDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/", async ([FromBody] CreateTaxCodeCommand cmd, ISender m, CancellationToken ct) => { var code = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetTaxCode", new { code }, code); })
            .RequirePermission(MasterDataPermissions.TaxCodes.Create).WithIdempotency().WithName("CreateTaxCode")
            .WithSummary("Create a tax code").WithDescription("Creates a new tenant tax code and returns its code.")
            .Accepts<CreateTaxCodeCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{code}", async ([Description("Unique code of the tax code.")] string code, [FromBody] UpdateTaxCodeRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdateTaxCodeCommand(code, request.Name, request.InternationalName, request.TaxType, request.Rate, request.IsInclusive, request.IsRecoverable, request.RoundingMode, request.EffectiveFrom, request.EffectiveTo, request.SalesGlAccountCode, request.PurchaseGlAccountCode, request.SortOrder), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.Update).WithName("UpdateTaxCode")
            .WithSummary("Update a tax code").WithDescription("Updates localized names, rate, tax type, effective dates, rounding mode, and GL account hooks.")
            .Accepts<UpdateTaxCodeRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{code}/set-default", async ([Description("Unique code of the tax code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new SetDefaultTaxCodeCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.Update).WithName("SetDefaultTaxCode")
            .WithSummary("Set default tax code").WithDescription("Marks the specified active tax code as the tenant default.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapPatch("/{code}/activate", async ([Description("Unique code of the tax code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivateTaxCodeCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.Activate).WithName("ActivateTaxCode")
            .WithSummary("Activate a tax code").WithDescription("Activates an inactive tax code.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{code}/deactivate", async ([Description("Unique code of the tax code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivateTaxCodeCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.Activate).WithName("DeactivateTaxCode")
            .WithSummary("Deactivate a tax code").WithDescription("Deactivates a non-default tax code.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapDelete("/{code}", async ([Description("Unique code of the tax code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeleteTaxCodeCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TaxCodes.Delete).WithName("DeleteTaxCode")
            .WithSummary("Soft-delete a custom tax code").WithDescription("Soft-deletes a non-system-seeded, non-default tax code.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
