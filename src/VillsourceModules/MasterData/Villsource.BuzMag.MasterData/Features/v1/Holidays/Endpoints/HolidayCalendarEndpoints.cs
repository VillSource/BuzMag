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
using Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;
using Villsource.BuzMag.MasterData.Contracts.v1.Holidays;

namespace Villsource.BuzMag.MasterData.Features.v1.Holidays.Endpoints;

public sealed record UpdateHolidayCalendarRequest(
    string Name,
    string InternationalName,
    string CountryCode,
    string? Description = null);

public sealed record UpsertHolidayEntryRequest(
    DateOnly HolidayDate,
    string Name,
    string? InternationalName,
    string HolidayType,
    DateOnly? SubstituteForDate = null,
    bool IsPaidByDefault = true);

public sealed record CloneHolidayCalendarYearRequest(
    int SourceYear,
    string TargetHolidayCalendarRefId,
    int TargetYear,
    bool OverwriteExisting = false);

public static class HolidayCalendarEndpoints
{
    public static IEndpointRouteBuilder MapHolidayCalendarEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/holiday-calendars").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchHolidayCalendarsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.View)
            .WithName("SearchHolidayCalendars")
            .WithSummary("Search holiday calendars")
            .WithDescription("Searches and paginates holiday calendars with optional country code, keyword, active, and template filters.")
            .Produces<PagedResponse<HolidayCalendarSummaryDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{refId}", async ([Description("Holiday calendar reference ID.")] string refId, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetHolidayCalendarByRefIdQuery(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.View)
            .WithName("GetHolidayCalendarByRefId")
            .WithSummary("Get holiday calendar by reference ID")
            .WithDescription("Retrieves a holiday calendar and all its entries.")
            .Produces<HolidayCalendarDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-code/{code}", async ([Description("Unique code of the holiday calendar.")] string code, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetHolidayCalendarByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.View)
            .WithName("GetHolidayCalendarByCode")
            .WithSummary("Get holiday calendar by code")
            .WithDescription("Retrieves a holiday calendar and all its entries by calendar code.")
            .Produces<HolidayCalendarDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async ([FromBody] CreateHolidayCalendarCommand cmd, ISender m, CancellationToken ct) =>
            {
                string refId = await m.Send(cmd, ct).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetHolidayCalendarByRefId", new { refId }, refId);
            })
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Create)
            .WithIdempotency()
            .WithName("CreateHolidayCalendar")
            .WithSummary("Create a holiday calendar")
            .WithDescription("Creates a new holiday calendar and returns its reference ID.")
            .Accepts<CreateHolidayCalendarCommand>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async ([Description("Holiday calendar reference ID.")] string refId, [FromBody] UpdateHolidayCalendarRequest request, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new UpdateHolidayCalendarCommand(refId, request.Name, request.InternationalName, request.CountryCode, request.Description), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Update)
            .WithName("UpdateHolidayCalendar")
            .WithSummary("Update a holiday calendar")
            .WithDescription("Updates localized names, country code, and description for a holiday calendar.")
            .Accepts<UpdateHolidayCalendarRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/activate", async ([Description("Holiday calendar reference ID.")] string refId, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new ActivateHolidayCalendarCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Activate)
            .WithName("ActivateHolidayCalendar")
            .WithSummary("Activate a holiday calendar")
            .WithDescription("Activates an inactive holiday calendar.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/deactivate", async ([Description("Holiday calendar reference ID.")] string refId, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new DeactivateHolidayCalendarCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Activate)
            .WithName("DeactivateHolidayCalendar")
            .WithSummary("Deactivate a holiday calendar")
            .WithDescription("Deactivates an active holiday calendar.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}", async ([Description("Holiday calendar reference ID.")] string refId, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new DeleteHolidayCalendarCommand(refId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Delete)
            .WithName("DeleteHolidayCalendar")
            .WithSummary("Soft-delete a holiday calendar")
            .WithDescription("Soft-deletes a non-system-template holiday calendar.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{refId}/entries", async ([Description("Holiday calendar reference ID.")] string refId, [FromBody] UpsertHolidayEntryRequest request, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new UpsertHolidayEntryCommand(refId, request.HolidayDate, request.Name, request.InternationalName, request.HolidayType, request.SubstituteForDate, request.IsPaidByDefault), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Update)
            .WithName("UpsertHolidayEntry")
            .WithSummary("Upsert a holiday entry")
            .WithDescription("Creates or updates a holiday entry for the specified calendar and date.")
            .Accepts<UpsertHolidayEntryRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}/entries/{entryRefId}", async ([Description("Holiday calendar reference ID.")] string refId, [Description("Holiday entry reference ID.")] string entryRefId, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new RemoveHolidayEntryCommand(refId, entryRefId), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Update)
            .WithName("RemoveHolidayEntry")
            .WithSummary("Remove a holiday entry")
            .WithDescription("Soft-deletes a holiday entry from the specified calendar.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{refId}/years/{year:int}/entries", async ([Description("Holiday calendar reference ID.")] string refId, [Description("Calendar year.")] int year, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetHolidayEntriesByYearQuery(refId, year), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.View)
            .WithName("GetHolidayEntriesByYear")
            .WithSummary("Get holiday entries by year")
            .WithDescription("Lists all holiday entries for the specified calendar and year.")
            .Produces<IReadOnlyList<HolidayEntryDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{refId}/clone-year", async ([Description("Source holiday calendar reference ID.")] string refId, [FromBody] CloneHolidayCalendarYearRequest request, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new CloneHolidayCalendarYearCommand(refId, request.SourceYear, request.TargetHolidayCalendarRefId, request.TargetYear, request.OverwriteExisting), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.Update)
            .WithName("CloneHolidayCalendarYear")
            .WithSummary("Clone holiday calendar year")
            .WithDescription("Copies holiday entries from a source calendar/year to a target calendar/year without mutating the source.")
            .Accepts<CloneHolidayCalendarYearRequest>("application/json")
            .Produces<CloneHolidayCalendarYearResultDto>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{refId}/holidays-in-range", async ([Description("Holiday calendar reference ID.")] string refId, [FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetHolidaysInRangeQuery(refId, fromDate, toDate), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.HolidayCalendars.View)
            .WithName("GetHolidaysInRange")
            .WithSummary("Get holidays in date range")
            .WithDescription("Returns holiday entries falling within the inclusive date range.")
            .Produces<IReadOnlyList<HolidayEntryDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
