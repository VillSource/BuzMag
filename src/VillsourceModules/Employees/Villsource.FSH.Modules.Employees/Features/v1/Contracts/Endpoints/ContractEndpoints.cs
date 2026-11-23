using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.Employees.Constants;
using Villsource.FSH.Modules.Employees.Contracts.Authorization;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Queries;

namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Endpoints;

public static class ContractEndpoints
{
    public static IEndpointRouteBuilder MapContractEndpoints(this IEndpointRouteBuilder app)
    {
        var contracts = app.MapGroup("/contracts")
            .WithTags(ApiTags.Contracts)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        contracts.MapGet("/", async (
                [AsParameters] SearchContractsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("SearchContracts")
            .WithSummary("Search employment contracts")
            .WithDescription("Searches and paginates employment contracts with optional employee, employment, type, and status filters.")
            .RequirePermission(EmployeesPermissions.Contracts.View)
            .Produces<PagedResponse<ContractSummaryResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        contracts.MapGet("/{refId}", async (
                [Description("Unique reference ID of the contract.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetContractByRefIdQuery(refId), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetContract")
            .WithSummary("Get employment contract detail")
            .RequirePermission(EmployeesPermissions.Contracts.View)
            .Produces<ContractDetailResponse>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        contracts.MapPost("/", async (
                [FromBody] CreateContractRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetContract", new { refId }, refId);
            })
            .WithName("CreateContract")
            .WithSummary("Create an employment contract")
            .RequirePermission(EmployeesPermissions.Contracts.Create)
            .Accepts<CreateContractRequest>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        contracts.MapPut("/{refId}", async (
                [Description("Unique reference ID of the contract.")] string refId,
                [FromBody] UpdateContractRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("UpdateContract")
            .WithSummary("Update an employment contract")
            .RequirePermission(EmployeesPermissions.Contracts.Update)
            .Accepts<UpdateContractRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        contracts.MapPatch("/{refId}/activate", async (
                [Description("Unique reference ID of the contract.")] string refId,
                [FromBody] ActivateContractRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("ActivateContract")
            .WithSummary("Activate a draft or expired employment contract")
            .RequirePermission(EmployeesPermissions.Contracts.Update)
            .Accepts<ActivateContractRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        contracts.MapPost("/{refId}/renew", async (
                [Description("Unique reference ID of the contract to renew.")] string refId,
                [FromBody] RenewContractRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var newRefId = await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetContract", new { refId = newRefId }, newRefId);
            })
            .WithName("RenewContract")
            .WithSummary("Renew an employment contract and create the successor active contract")
            .RequirePermission(EmployeesPermissions.Contracts.Create)
            .Accepts<RenewContractRequest>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        contracts.MapPost("/{refId}/terminate", async (
                [Description("Unique reference ID of the contract.")] string refId,
                [FromBody] TerminateContractRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("TerminateContract")
            .WithSummary("Terminate an employment contract")
            .RequirePermission(EmployeesPermissions.Contracts.Terminate)
            .Accepts<TerminateContractRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        contracts.MapDelete("/{refId}", async (
                [Description("Unique reference ID of the contract.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new DeleteContractCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("DeleteContract")
            .WithSummary("Soft-delete an inactive employment contract")
            .RequirePermission(EmployeesPermissions.Contracts.Delete)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/employees/{employeeRefId}/contracts", async (
                [Description("Unique reference ID of the employee.")] string employeeRefId,
                ISender mediator,
                CancellationToken cancellationToken,
                [FromQuery] bool activeOnly = false) =>
            {
                var result = await mediator.Send(new GetEmployeeContractsQuery(employeeRefId, activeOnly), cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmployeeContracts")
            .WithTags(ApiTags.Contracts)
            .WithSummary("Get contracts for an employee")
            .RequireAuthorization()
            .RequirePermission(EmployeesPermissions.Contracts.View)
            .Produces<IReadOnlyList<ContractSummaryResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/employments/{employmentRefId}/contracts", async (
                [Description("Unique reference ID of the employment.")] string employmentRefId,
                ISender mediator,
                CancellationToken cancellationToken,
                [FromQuery] bool activeOnly = false) =>
            {
                var result = await mediator.Send(new GetEmploymentContractsQuery(employmentRefId, activeOnly), cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmploymentContracts")
            .WithTags(ApiTags.Contracts)
            .WithSummary("Get contracts mapped to a specific employment")
            .RequireAuthorization()
            .RequirePermission(EmployeesPermissions.Contracts.View)
            .Produces<IReadOnlyList<ContractSummaryResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
