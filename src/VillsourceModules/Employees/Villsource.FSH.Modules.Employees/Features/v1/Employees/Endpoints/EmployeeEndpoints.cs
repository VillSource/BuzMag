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
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Queries;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Endpoints;

public static class EmployeeEndpoints
{
    public static IEndpointRouteBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/employees")
            .WithTags(ApiTags.Employees)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchEmployeesRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("SearchEmployees")
            .WithSummary("Search employee directory")
            .WithDescription("Searches and paginates employees with optional filters for legal entity, org unit, position, status, employment type, and user binding.")
            .RequirePermission(EmployeesPermissions.Employees.View)
            .Produces<PagedResponse<EmployeeSummaryResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/lookups", async (
                [AsParameters] GetEmployeeLookupsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmployeeLookups")
            .WithSummary("List employee lookups")
            .WithDescription("Retrieves a lightweight directory list of employees for selectors and autocomplete.")
            .RequirePermission(EmployeesPermissions.Employees.View)
            .Produces<IReadOnlyList<EmployeeLookupResponse>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/me", async (
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetMyEmployeeProfileQuery(), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetMyEmployeeProfile")
            .WithSummary("Get current user's employee profile")
            .WithDescription("Retrieves the employee profile bound to the currently authenticated user ID.")
            .Produces<EmployeeDetailResponse>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-user/{userId}", async (
                [Description("Identity User ID linked to the employee.")] string userId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetEmployeeByUserIdQuery(userId), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmployeeByUserId")
            .WithSummary("Get employee by Identity User ID")
            .RequirePermission(EmployeesPermissions.Employees.ViewSensitive)
            .Produces<EmployeeDetailResponse>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{refId}", async (
                [Description("Unique reference ID of the employee.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetEmployeeByRefIdQuery(refId), cancellationToken).ConfigureAwait(false);
                return Results.Ok(result.ToResponse());
            })
            .WithName("GetEmployee")
            .WithSummary("Get employee by reference ID")
            .RequirePermission(EmployeesPermissions.Employees.ViewSensitive)
            .Produces<EmployeeDetailResponse>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
                [FromBody] CreateEmployeeRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetEmployee", new { refId }, refId);
            })
            .WithName("CreateEmployeeProfile")
            .WithSummary("Create an employee")
            .RequirePermission(EmployeesPermissions.Employees.Create)
            .Accepts<CreateEmployeeRequest>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{refId}", async (
                [Description("Unique reference ID of the employee.")] string refId,
                [FromBody] UpdateEmployeeRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("UpdateEmployee")
            .WithSummary("Update an employee")
            .RequirePermission(EmployeesPermissions.Employees.Update)
            .Accepts<UpdateEmployeeRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{refId}/status", async (
                [Description("Unique reference ID of the employee.")] string refId,
                [FromBody] UpdateEmployeeStatusRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("UpdateEmployeeStatus")
            .WithSummary("Update employee status")
            .RequirePermission(EmployeesPermissions.Employees.Update)
            .Accepts<UpdateEmployeeStatusRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}/user", async (
                [Description("Unique reference ID of the employee.")] string refId,
                [FromBody] BindEmployeeUserRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("BindEmployeeUser")
            .WithSummary("Bind an Identity user account to an employee")
            .RequirePermission(EmployeesPermissions.Employees.ManageUserLink)
            .Accepts<BindEmployeeUserRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{refId}/user", async (
                [Description("Unique reference ID of the employee.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new UnbindEmployeeUserCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("UnbindEmployeeUser")
            .WithSummary("Unbind Identity user account from an employee")
            .RequirePermission(EmployeesPermissions.Employees.ManageUserLink)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/activate", async (
                [Description("Unique reference ID of the employee.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new ActivateEmployeeCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("ActivateEmployee")
            .WithSummary("Activate an employee")
            .RequirePermission(EmployeesPermissions.Employees.Update)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/deactivate", async (
                [Description("Unique reference ID of the employee.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new DeactivateEmployeeCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("DeactivateEmployee")
            .WithSummary("Deactivate an employee")
            .RequirePermission(EmployeesPermissions.Employees.Update)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{refId}/terminate", async (
                [Description("Unique reference ID of the employee.")] string refId,
                [FromBody] TerminateEmployeeRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(request.ToCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("TerminateEmployee")
            .WithSummary("Terminate an employee and end active employments")
            .RequirePermission(EmployeesPermissions.Employees.Terminate)
            .Accepts<TerminateEmployeeRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}", async (
                [Description("Unique reference ID of the employee.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(await mediator.Send(new DeleteEmployeeCommand(refId), cancellationToken).ConfigureAwait(false));
            })
            .WithName("DeleteEmployee")
            .WithSummary("Soft-delete an employee")
            .RequirePermission(EmployeesPermissions.Employees.Delete)
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
