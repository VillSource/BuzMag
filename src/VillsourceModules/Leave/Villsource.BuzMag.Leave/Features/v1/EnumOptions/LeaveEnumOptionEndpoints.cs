using System.ComponentModel;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.v1.EnumOptions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Features.v1.EnumOptions;

public static class LeaveEnumOptionEndpoints
{
    public static IEndpointRouteBuilder MapLeaveEnumOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/enum")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/leave-unit-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetLeaveUnitTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumLeaveUnitTypes").WithSummary("Enum leave unit types")
            .WithDescription("Retrieves unified option items for LeaveUnitType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/leave-day-portions", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetLeaveDayPortionEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumLeaveDayPortions").WithSummary("Enum leave day portions")
            .WithDescription("Retrieves unified option items for LeaveDayPortion SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/accrual-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetAccrualTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumAccrualTypes").WithSummary("Enum accrual types")
            .WithDescription("Retrieves unified option items for AccrualType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/leave-ledger-transaction-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetLeaveLedgerTransactionTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumLeaveLedgerTransactionTypes").WithSummary("Enum leave ledger transaction types")
            .WithDescription("Retrieves unified option items for LeaveLedgerTransactionType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/leave-request-statuses", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetLeaveRequestStatusEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumLeaveRequestStatuses").WithSummary("Enum leave request statuses")
            .WithDescription("Retrieves unified option items for LeaveRequestStatus SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/workflow-dispatch-statuses", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkflowDispatchStatusEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumWorkflowDispatchStatuses").WithSummary("Enum workflow dispatch statuses")
            .WithDescription("Retrieves unified option items for WorkflowDispatchStatus SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        return app;
    }
}
