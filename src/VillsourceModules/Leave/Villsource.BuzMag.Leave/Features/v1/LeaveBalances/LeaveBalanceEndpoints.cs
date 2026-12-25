using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.Authorization;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveBalances;

public static class LeaveBalanceEndpoints
{
    public static IEndpointRouteBuilder MapLeaveBalanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/balances")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [FromQuery] string employeeRefId,
                [FromQuery] int policyYear,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLeaveBalancesByEmployeeAndYearQuery(employeeRefId, policyYear), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeaveBalances.View)
            .WithName("GetLeaveBalancesByEmployeeAndYear")
            .WithSummary("Get leave balances for an employee and policy year")
            .Produces<IReadOnlyList<LeaveBalanceDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}/ledger", async (
                string refId,
                [FromQuery] int pageNumber,
                [FromQuery] int pageSize,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetLeaveLedgerEntriesQuery(refId, pageNumber <= 0 ? 1 : pageNumber, pageSize <= 0 ? 50 : pageSize),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeaveBalances.View)
            .WithName("GetLeaveLedgerEntries")
            .WithSummary("Get ledger entries for a leave balance")
            .Produces<PagedResponse<LeaveLedgerEntryDto>>(StatusCodes.Status200OK);

        group.MapPost("/accrue", async (
                [FromBody] AccrueLeaveBalanceCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeaveBalances.Accrue)
            .WithName("AccrueLeaveBalance")
            .WithSummary("Initialize or accrue a leave balance")
            .Produces<LeaveBalanceDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/adjust", async (
                [FromBody] AdjustLeaveBalanceCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.LeaveBalances.Adjust)
            .WithName("AdjustLeaveBalance")
            .WithSummary("Adjust a leave balance")
            .Produces<LeaveBalanceDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return app;
    }
}
