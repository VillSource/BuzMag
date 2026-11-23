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
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Queries;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Endpoints;

public static class EmploymentEndpoints
{
    public static IEndpointRouteBuilder MapEmploymentEndpoints(this IEndpointRouteBuilder app)
    {
        var employments = app.MapGroup("/employments")
            .WithTags(ApiTags.Employments)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        employments.MapGet("/", async (
                [AsParameters] SearchEmploymentsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("SearchEmployments")
            .WithSummary("Search employments")
            .WithDescription("Searches and paginates employee position employments with optional filters.")
            .RequirePermission(EmployeesPermissions.Employments.View)
            .Produces<PagedResponse<EmploymentSummaryResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        employments.MapGet("/{refId}", async (
                [Description("Unique reference ID of the employment.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetEmploymentByRefIdQuery(refId), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmployment")
            .WithSummary("Get employment detail")
            .RequirePermission(EmployeesPermissions.Employments.View)
            .Produces<EmploymentDetailResponse>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        employments.MapPost("/", async (
                [FromBody] AssignEmploymentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetEmployment", new { refId }, refId);
            })
            .WithName("AssignEmployment")
            .WithSummary("Assign an employment position to an employee")
            .RequirePermission(EmployeesPermissions.Employments.Create)
            .Accepts<AssignEmploymentRequest>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employments.MapPut("/{refId}", async (
                [Description("Unique reference ID of the employment.")] string refId,
                [FromBody] UpdateEmploymentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("UpdateEmployment")
            .WithSummary("Update an employment")
            .RequirePermission(EmployeesPermissions.Employments.Update)
            .Accepts<UpdateEmploymentRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employments.MapPost("/{refId}/end", async (
                [Description("Unique reference ID of the employment.")] string refId,
                [FromBody] EndEmploymentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("EndEmployment")
            .WithSummary("End an active employment")
            .RequirePermission(EmployeesPermissions.Employments.End)
            .Accepts<EndEmploymentRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        employments.MapPatch("/{refId}/set-primary", async (
                [Description("Unique reference ID of the employment.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new SetPrimaryEmploymentCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("SetPrimaryEmployment")
            .WithSummary("Promote an employment to Primary")
            .RequirePermission(EmployeesPermissions.Employments.Update)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employments.MapPut("/{refId}/contract", async (
                [Description("Unique reference ID of the employment.")] string refId,
                [FromBody] MapEmploymentContractRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("MapEmploymentContract")
            .WithSummary("Map or unmap an employment contract to an employment")
            .RequirePermission(EmployeesPermissions.Employments.Update)
            .Accepts<MapEmploymentContractRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employments.MapDelete("/{refId}", async (
                [Description("Unique reference ID of the employment.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new DeleteEmploymentCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("DeleteEmployment")
            .WithSummary("Soft-delete an ended employment")
            .RequirePermission(EmployeesPermissions.Employments.Delete)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/employees/{employeeRefId}/employments", async (
                [Description("Unique reference ID of the employee.")] string employeeRefId,
                ISender mediator,
                CancellationToken cancellationToken,
                [FromQuery] bool activeOnly = false) =>
            {
                var result = await mediator.Send(new GetEmployeeEmploymentsQuery(employeeRefId, activeOnly), cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmployeeEmployments")
            .WithTags(ApiTags.Employments)
            .WithSummary("Get employments for an employee")
            .RequireAuthorization()
            .RequirePermission(EmployeesPermissions.Employments.View)
            .Produces<IReadOnlyList<EmploymentSummaryResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/positions/{positionRefId}/incumbents", async (
                [Description("Unique reference ID of the position.")] string positionRefId,
                ISender mediator,
                CancellationToken cancellationToken,
                [FromQuery] bool includeActing = false,
                [FromQuery] DateTimeOffset? asOfUtc = null) =>
            {
                var result = await mediator.Send(new GetPositionIncumbentsQuery(positionRefId, includeActing, asOfUtc), cancellationToken)
                    .ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetPositionIncumbents")
            .WithTags(ApiTags.Employments)
            .WithSummary("Get current incumbents of a position")
            .RequireAuthorization()
            .RequirePermission(EmployeesPermissions.Employments.View)
            .Produces<IReadOnlyList<PositionIncumbentResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
