using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.OpenApi;
using Villsource.BuzMag.Workflows.Contracts.Authorization;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var group = app.MapGroup("/tasks")
            .AddOpenApiOperationTransformer((operation, _, _) =>
            {
                foreach (var parameter in operation.Parameters ?? [])
                {
                    if (parameter.Schema is not OpenApiSchema schema)
                    {
                        continue;
                    }
                    if (parameter.Name == "status")
                    {
                        WorkflowTaskSchemaTransformer.SpecifyStatus(schema);
                    }
                    if (parameter.Name is "pageSize" or "pageNumber")
                    {
                        WorkflowTaskSchemaTransformer.SpecifyInteger(schema);
                    }
                }
                return Task.CompletedTask;
            })
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/awaiting-my-action", async (
                [FromQuery, Description("One-based page number."), Range(1, int.MaxValue / 100), DefaultValue(1)] int? pageNumber,
                [FromQuery, Description("Maximum tasks per page."), Range(1, 100), DefaultValue(20)] int? pageSize,
                ISender mediator,
                CancellationToken cancellationToken) =>
            Results.Ok(await mediator.Send(new ListTasksQuery(true)
                { PageNumber = pageNumber, PageSize = pageSize }, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(WorkflowsPermissions.ViewTasks)
            .WithName("ListWorkflowTasksAwaitingMyAction")
            .WithSummary("List tasks awaiting my action")
            .WithDescription("Returns actionable assignments for the signed-in user, newest first. Use instanceId to list or submit user actions.")
            .Produces<PagedResponse<WorkflowTaskDto>>(StatusCodes.Status200OK, "application/json");

        group.MapGet("/my-tasks", async (
                [FromQuery, Description("One-based page number."), Range(1, int.MaxValue / 100), DefaultValue(1)] int? pageNumber,
                [FromQuery, Description("Maximum tasks per page."), Range(1, 100), DefaultValue(20)] int? pageSize,
                [FromQuery, Description("Case-sensitive execution status. Omit to include all statuses.")] string? status,
                ISender mediator,
                CancellationToken cancellationToken) =>
            Results.Ok(await mediator.Send(new ListTasksQuery(false, status)
                { PageNumber = pageNumber, PageSize = pageSize }, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(WorkflowsPermissions.ViewTasks)
            .WithName("ListMyWorkflowTasks")
            .WithSummary("Track tasks for documents I own or workflows I started")
            .WithDescription("Returns each document once, newest first. Running documents can be unassigned. Execution and business status are independent of the displayed review. Tracking a document does not grant permission to act on it.")
            .Produces<PagedResponse<WorkflowTaskDto>>(StatusCodes.Status200OK, "application/json");

        return app;
    }
}
