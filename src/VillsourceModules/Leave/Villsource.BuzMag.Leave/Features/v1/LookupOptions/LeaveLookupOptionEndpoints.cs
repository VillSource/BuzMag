using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.v1.LookupOptions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Features.v1.LookupOptions;

public static class LeaveLookupOptionEndpoints
{
    public static IEndpointRouteBuilder MapLeaveLookupOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/lookup")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/leave-types", async ([AsParameters] GetLeaveTypeLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupLeaveTypes").WithSummary("Lookup leave types")
            .WithDescription("Retrieves paginated unified option items for leave types keyed by reference ID (refId).")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/leave-policies", async ([AsParameters] GetLeavePolicyLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupLeavePolicies").WithSummary("Lookup leave policies")
            .WithDescription("Retrieves paginated unified option items for leave policies keyed by reference ID (refId).")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
