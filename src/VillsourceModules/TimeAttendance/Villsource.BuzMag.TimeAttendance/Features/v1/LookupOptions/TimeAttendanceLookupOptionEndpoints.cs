using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.LookupOptions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.LookupOptions;

public static class TimeAttendanceLookupOptionEndpoints
{
    public static IEndpointRouteBuilder MapTimeAttendanceLookupOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/lookup")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/shifts", async ([AsParameters] GetShiftLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupShifts").WithSummary("Lookup shift definitions")
            .WithDescription("Retrieves paginated unified option items for shift definitions keyed by reference ID (refId).")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/schedule-templates", async ([AsParameters] GetWorkScheduleTemplateLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupScheduleTemplates").WithSummary("Lookup work schedule templates")
            .WithDescription("Retrieves paginated unified option items for work schedule templates keyed by reference ID (refId).")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
