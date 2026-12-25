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

        group.MapPost("/", async (
                [FromBody] TriggerUserActionRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new TriggerUserActionCommand(
                    InstanceId: request.InstanceId,
                    CorrelationId: request.CorrelationId,
                    ActivityId: request.ActivityId,
                    Action: request.Action,
                    CustomActionName: request.CustomActionName,
                    Payload: request.Payload,
                    Metadata: request.Metadata);

                TriggerUserActionResponse result = await mediator
                    .Send(command, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(result);
            })
            .RequirePermission(WorkflowsPermissions.UserActions.Execute)
            .WithName("TriggerWorkflowUserAction")
            .WithSummary("Trigger a UserActionEvent on a running workflow instance")
            .WithDescription("Sends the supplied payload to the target UserActionEvent matching InstanceId, CorrelationId, and optional ActivityId.")
            .Produces<TriggerUserActionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
