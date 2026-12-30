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

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Endpoints;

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
                [FromRoute, Description("Workflow instance ID."), StringLength(256, MinimumLength = 1)] string instanceId,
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
            .WithSummary("List awaiting user actions for a workflow instance")
            .WithDescription("Returns active UserActionEvent bookmarks waiting on the given workflow instance with actionName, eventName, and context for rendering action buttons.")
            .Produces<IReadOnlyList<PendingUserActionDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
