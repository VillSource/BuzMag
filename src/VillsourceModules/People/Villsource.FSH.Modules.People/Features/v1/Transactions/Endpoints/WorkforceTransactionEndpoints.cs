using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Features.v1.Persons.Endpoints;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Endpoints;

public static class WorkforceTransactionEndpoints
{
    public static IEndpointRouteBuilder MapWorkforceTransactionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/transactions")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchWorkforceTransactionsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.View)
            .WithName("SearchWorkforceTransactions")
            .WithSummary("Search immutable bitemporal workforce transaction ledger")
            .Produces<PagedResponse<WorkforceTransactionSummaryDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{transactionRefId}", async (
                string transactionRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkforceTransactionByRefIdQuery(transactionRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.View)
            .WithName("GetWorkforceTransactionByRefId")
            .WithSummary("Get workforce transaction detail including before/after JSON snapshots")
            .Produces<WorkforceTransactionDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-person/{personRefId}/timeline", async (
                string personRefId,
                string? workRelationshipRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetPersonTimelineQuery(personRefId, workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.View)
            .WithName("GetPersonTransactionTimeline")
            .WithSummary("Get complete chronological workforce transaction history for a person")
            .Produces<IReadOnlyList<WorkforceTransactionSummaryDto>>(StatusCodes.Status200OK);

        group.MapPost("/{transactionRefId}/cancel-scheduled", async (
                string transactionRefId,
                [FromBody] ReasonOnlyRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new CancelScheduledTransactionCommand(transactionRefId, body.Reason), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.CancelScheduled)
            .WithName("CancelScheduledWorkforceTransaction")
            .WithSummary("Cancel a future-dated scheduled workforce transaction and revert its pending slices")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
