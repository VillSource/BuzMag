using System.ComponentModel;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.EnumOptions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.EnumOptions;

public static class TimeAttendanceEnumOptionEndpoints
{
    public static IEndpointRouteBuilder MapTimeAttendanceEnumOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/enum")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/schedule-modes", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetScheduleModeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumScheduleModes").WithSummary("Enum schedule modes")
            .WithDescription("Retrieves unified option items for ScheduleMode SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/holiday-behaviors", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetHolidayBehaviorEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumHolidayBehaviors").WithSummary("Enum holiday behaviors")
            .WithDescription("Retrieves unified option items for HolidayBehavior SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/roster-entry-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetRosterEntryTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumRosterEntryTypes").WithSummary("Enum roster entry types")
            .WithDescription("Retrieves unified option items for RosterEntryType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/roster-statuses", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetRosterStatusEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumRosterStatuses").WithSummary("Enum roster statuses")
            .WithDescription("Retrieves unified option items for RosterStatus SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/effective-day-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetEffectiveDayTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumEffectiveDayTypes").WithSummary("Enum effective day types")
            .WithDescription("Retrieves unified option items for EffectiveDayType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/schedule-resolution-sources", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetScheduleResolutionSourceEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumScheduleResolutionSources").WithSummary("Enum schedule resolution sources")
            .WithDescription("Retrieves unified option items for ScheduleResolutionSource SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        return app;
    }
}
