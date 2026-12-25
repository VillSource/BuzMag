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
using Villsource.BuzMag.MasterData.Contracts.Dtos.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Contracts.v1.UnitsOfMeasure;

namespace Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Endpoints;

public sealed record UpdateUnitOfMeasureRequest(
    string Name,
    string InternationalName,
    string Symbol,
    string Dimension,
    int DecimalPlaces = 2,
    string RoundingMode = "HALF_UP",
    bool IsBaseUnit = false,
    int SortOrder = 0);

public sealed record UpdateUomConversionRequest(
    decimal Factor,
    bool AllowInverse = true,
    string? Description = null);

public static class UnitOfMeasureEndpoints
{
    public static IEndpointRouteBuilder MapUnitOfMeasureEndpoints(this IEndpointRouteBuilder app)
    {
        var uoms = app.MapGroup("/units-of-measure").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        uoms.MapGet("/", async ([AsParameters] SearchUnitsOfMeasureQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.View).WithName("SearchUnitsOfMeasure")
            .WithSummary("Search units of measure").WithDescription("Searches and paginates units of measure with optional dimension, base-unit, keyword, and active status filters.")
            .Produces<PagedResponse<UnitOfMeasureDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        uoms.MapGet("/convert", async ([Description("Quantity to convert.")] decimal quantity, [Description("Source UoM code (e.g. DOZ).")] string fromUomCode, [Description("Target UoM code (e.g. PCS).")] string toUomCode, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ConvertUomQuantityQuery(quantity, fromUomCode, toUomCode), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.View).WithName("ConvertUomQuantity")
            .WithSummary("Convert quantity between UoMs").WithDescription("Converts a quantity using direct, inverse, or multi-hop (up to 4 hops) conversion paths between active units.")
            .Produces<UomConversionResultDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        uoms.MapGet("/{code}", async ([Description("Unique code of the unit of measure (e.g. EA, KG, PCS).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetUnitOfMeasureByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.View).WithName("GetUnitOfMeasure")
            .WithSummary("Get unit of measure by code").WithDescription("Retrieves detailed unit of measure metadata including dimension, decimal precision, and rounding rule.")
            .Produces<UnitOfMeasureDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        uoms.MapPost("/", async ([FromBody] CreateUnitOfMeasureCommand cmd, ISender m, CancellationToken ct) => { var code = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetUnitOfMeasure", new { code }, code); })
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Create).WithIdempotency().WithName("CreateUnitOfMeasure")
            .WithSummary("Create a unit of measure").WithDescription("Creates a new tenant unit of measure and returns its code.")
            .Accepts<CreateUnitOfMeasureCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);
        uoms.MapPut("/{code}", async ([Description("Unique code of the unit of measure.")] string code, [FromBody] UpdateUnitOfMeasureRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdateUnitOfMeasureCommand(code, request.Name, request.InternationalName, request.Symbol, request.Dimension, request.DecimalPlaces, request.RoundingMode, request.IsBaseUnit, request.SortOrder), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Update).WithName("UpdateUnitOfMeasure")
            .WithSummary("Update a unit of measure").WithDescription("Updates display names, symbol, dimension, precision, rounding mode, and base-unit flag.")
            .Accepts<UpdateUnitOfMeasureRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        uoms.MapPatch("/{code}/activate", async ([Description("Unique code of the unit of measure.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivateUnitOfMeasureCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Activate).WithName("ActivateUnitOfMeasure")
            .WithSummary("Activate a unit of measure").WithDescription("Activates an inactive unit of measure.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        uoms.MapPatch("/{code}/deactivate", async ([Description("Unique code of the unit of measure.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivateUnitOfMeasureCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Activate).WithName("DeactivateUnitOfMeasure")
            .WithSummary("Deactivate a unit of measure").WithDescription("Deactivates an active unit of measure.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        uoms.MapDelete("/{code}", async ([Description("Unique code of the unit of measure.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeleteUnitOfMeasureCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Delete).WithName("DeleteUnitOfMeasure")
            .WithSummary("Soft-delete a custom unit of measure").WithDescription("Soft-deletes a non-system-seeded unit of measure not referenced by conversions.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);

        var conv = app.MapGroup("/uom-conversions").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        conv.MapGet("/", async ([AsParameters] SearchUomConversionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.View).WithName("SearchUomConversions")
            .WithSummary("Search UoM conversions").WithDescription("Searches and paginates unit of measure conversion rules.")
            .Produces<PagedResponse<UomConversionDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        conv.MapGet("/{refId}", async ([Description("Unique reference ID of the UoM conversion rule.")] string refId, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetUomConversionByRefIdQuery(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.View).WithName("GetUomConversion")
            .WithSummary("Get UoM conversion by reference ID").WithDescription("Retrieves a single unit of measure conversion rule.")
            .Produces<UomConversionDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        conv.MapPost("/", async ([FromBody] CreateUomConversionCommand cmd, ISender m, CancellationToken ct) => { var refId = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetUomConversion", new { refId }, refId); })
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Create).WithIdempotency().WithName("CreateUomConversion")
            .WithSummary("Create a UoM conversion").WithDescription("Creates a conversion factor between two distinct units of measure and returns its reference ID.")
            .Accepts<CreateUomConversionCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        conv.MapPut("/{refId}", async ([Description("Unique reference ID of the UoM conversion rule.")] string refId, [FromBody] UpdateUomConversionRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdateUomConversionCommand(refId, request.Factor, request.AllowInverse, request.Description), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Update).WithName("UpdateUomConversion")
            .WithSummary("Update a UoM conversion").WithDescription("Updates conversion factor, inverse permission, and description.")
            .Accepts<UpdateUomConversionRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        conv.MapPatch("/{refId}/activate", async ([Description("Unique reference ID of the UoM conversion rule.")] string refId, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivateUomConversionCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Activate).WithName("ActivateUomConversion")
            .WithSummary("Activate a UoM conversion").WithDescription("Activates an inactive UoM conversion rule.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        conv.MapPatch("/{refId}/deactivate", async ([Description("Unique reference ID of the UoM conversion rule.")] string refId, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivateUomConversionCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Activate).WithName("DeactivateUomConversion")
            .WithSummary("Deactivate a UoM conversion").WithDescription("Deactivates an active UoM conversion rule.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        conv.MapDelete("/{refId}", async ([Description("Unique reference ID of the UoM conversion rule.")] string refId, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeleteUomConversionCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.UnitsOfMeasure.Delete).WithName("DeleteUomConversion")
            .WithSummary("Soft-delete a UoM conversion").WithDescription("Soft-deletes a UoM conversion rule.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
