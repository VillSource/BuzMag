using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Workflows.Contracts.Authorization;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

public static class UserActionEndpoints
{
    public static IEndpointRouteBuilder MapUserActionEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/user-actions")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{instanceId}", async (
                [FromRoute, Description("Workflow instance ID returned by a task list."), StringLength(256, MinimumLength = 1)] string instanceId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var query = new ListUserActionsQuery(InstanceId: instanceId);

                IReadOnlyList<PendingUserActionDto> result = await mediator
                    .Send(query, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(result);
            })
            .RequirePermission(WorkflowsPermissions.UserActions.View)
            .WithName("ListWorkflowUserActions")
            .WithSummary("List actions available to me for a workflow instance")
            .WithDescription("Returns each visible event name once. Use the action value when submitting a decision. An empty array means no visible actions are waiting.")
            .Produces<IReadOnlyList<PendingUserActionDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/", async (
                [FromBody] TriggerUserActionRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new TriggerUserActionCommand(
                    InstanceId: request.InstanceId,
                    Action: request.Action,
                    Payload: request.Payload,
                    Metadata: request.Metadata);

                TriggerUserActionResponse result = await mediator
                    .Send(command, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(result);
            })
            .RequirePermission(WorkflowsPermissions.UserActions.Execute)
            .WithName("TriggerWorkflowUserAction")
            .WithSummary("Submit a workflow action")
            .Accepts<TriggerUserActionRequest>("application/json")
            .WithDescription("Send instanceId and action, for example {\"instanceId\":\"wf-42\",\"action\":\"Approve\"}. The server matches assignments by instance, signed-in user and action. Check dispatched even on HTTP 200. No matching wait or an ambiguous assignment returns false.")
            .Produces<TriggerUserActionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
