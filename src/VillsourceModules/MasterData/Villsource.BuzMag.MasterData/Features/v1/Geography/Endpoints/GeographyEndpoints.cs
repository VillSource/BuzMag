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
using Villsource.BuzMag.MasterData.Contracts.Dtos.Geography;
using Villsource.BuzMag.MasterData.Contracts.v1.Geography;

namespace Villsource.BuzMag.MasterData.Features.v1.Geography.Endpoints;

public sealed record UpdateRegionRequest(
    string Name,
    string InternationalName,
    string RegionType = "PROVINCE",
    string? ParentRegionCode = null,
    string? PostalCodePrefix = null,
    int SortOrder = 0);

public static class GeographyEndpoints
{
    public static IEndpointRouteBuilder MapGeographyEndpoints(this IEndpointRouteBuilder app)
    {
        var countries = app.MapGroup("/countries").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        countries.MapGet("/", async ([AsParameters] SearchCountriesQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Countries.View).WithName("SearchCountries")
            .WithSummary("Search global ISO countries").WithDescription("Searches and paginates global ISO 3166-1 countries/territories with optional keyword and active status filters.")
            .Produces<PagedResponse<CountryDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        countries.MapGet("/{code}", async ([Description("ISO 3166-1 alpha-2 country code (e.g. TH, US).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetCountryByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Countries.View).WithName("GetCountry")
            .WithSummary("Get country by alpha-2 code").WithDescription("Retrieves detailed ISO 3166-1 country metadata including dial code, default currency, and postal validation regex.")
            .Produces<CountryDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        countries.MapGet("/{countryCode}/regions", async ([Description("ISO 3166-1 alpha-2 code of the parent country.")] string countryCode, [Description("Optional active status filter (defaults to true).")] bool? isActive, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetRegionsByCountryQuery(countryCode, isActive), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.View).WithName("GetRegionsByCountry")
            .WithSummary("List regions by country").WithDescription("Retrieves all subdivisions (provinces/states/municipalities) belonging to the specified country.")
            .Produces<IReadOnlyList<RegionDto>>(StatusCodes.Status200OK, "application/json");

        var regions = app.MapGroup("/regions").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        regions.MapGet("/", async ([AsParameters] SearchRegionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.View).WithName("SearchRegions")
            .WithSummary("Search regions").WithDescription("Searches and paginates regions/provinces/states with optional country, region type, keyword, and active status filters.")
            .Produces<PagedResponse<RegionDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        regions.MapGet("/{code}", async ([Description("Unique region code (e.g. TH-10, TH-50).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetRegionByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.View).WithName("GetRegion")
            .WithSummary("Get region by code").WithDescription("Retrieves a single region/province/state by its code.")
            .Produces<RegionDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        regions.MapPost("/", async ([FromBody] CreateRegionCommand cmd, ISender m, CancellationToken ct) => { var code = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetRegion", new { code }, code); })
            .RequirePermission(MasterDataPermissions.Regions.Create).WithIdempotency().WithName("CreateRegion")
            .WithSummary("Create a region").WithDescription("Creates a new region/subdivision under a country and returns its code.")
            .Accepts<CreateRegionCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        regions.MapPut("/{code}", async ([Description("Unique region code.")] string code, [FromBody] UpdateRegionRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdateRegionCommand(code, request.Name, request.InternationalName, request.RegionType, request.ParentRegionCode, request.PostalCodePrefix, request.SortOrder), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.Update).WithName("UpdateRegion")
            .WithSummary("Update a region").WithDescription("Updates localized names, region type, parent hierarchy, postal prefix, and sort order for a region.")
            .Accepts<UpdateRegionRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        regions.MapPatch("/{code}/activate", async ([Description("Unique region code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivateRegionCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.Activate).WithName("ActivateRegion")
            .WithSummary("Activate a region").WithDescription("Activates an inactive region.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        regions.MapPatch("/{code}/deactivate", async ([Description("Unique region code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivateRegionCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.Activate).WithName("DeactivateRegion")
            .WithSummary("Deactivate a region").WithDescription("Deactivates an active region.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        regions.MapDelete("/{code}", async ([Description("Unique region code.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeleteRegionCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Regions.Delete).WithName("DeleteRegion")
            .WithSummary("Soft-delete a custom region").WithDescription("Soft-deletes a non-system-seeded region with no child regions.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
