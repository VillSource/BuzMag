using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TimeZones;
using Villsource.BuzMag.MasterData.Contracts.v1.TimeZones;

namespace Villsource.BuzMag.MasterData.Features.v1.TimeZones.Endpoints;

public static class TimeZoneEndpoints
{
    public static IEndpointRouteBuilder MapTimeZoneEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/time-zones")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchTimeZonesQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TimeZones.View)
            .WithName("SearchTimeZones")
            .WithSummary("Search global IANA time zones")
            .WithDescription("Searches and paginates canonical IANA time zones with optional country, DST, UTC offset, active status, and keyword filters.")
            .Produces<PagedResponse<TimeZoneDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{*code}", async (
                [Description("Canonical IANA time zone ID (e.g. Asia/Bangkok, America/New_York, UTC).")] string code,
                ISender m,
                CancellationToken ct) =>
                Results.Ok(await m.Send(new GetTimeZoneByCodeQuery(Uri.UnescapeDataString(code)), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.TimeZones.View)
            .WithName("GetTimeZone")
            .WithSummary("Get time zone by IANA code")
            .WithDescription("Retrieves a global canonical IANA time zone definition by its ID (supports slashes or URL-encoded IDs).")
            .Produces<TimeZoneDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
