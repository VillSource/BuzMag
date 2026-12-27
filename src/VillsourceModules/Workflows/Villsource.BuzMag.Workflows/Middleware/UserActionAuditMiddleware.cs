using FSH.Framework.Shared.Identity.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Middleware;

/// <summary>Capture authenticated requests rejected before the command handler runs.</summary>
public sealed class UserActionAuditMiddleware(RequestDelegate next)
{
    internal static readonly object Handled = new();

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.GetEndpoint()?.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName != "TriggerWorkflowUserAction" ||
            !Guid.TryParse(context.User.GetUserId(), out var actor))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        bool finished = false;
        try
        {
            await next(context).ConfigureAwait(false);
            finished = true;
        }
        finally
        {
            if (!context.Items.ContainsKey(Handled) && (!finished || context.Response.StatusCode >= 400))
            {
                var command = context.Items[typeof(TriggerUserActionCommand)] as TriggerUserActionCommand;
                var db = context.RequestServices.GetRequiredService<WorkflowsDbContext>();
                db.UserActionLogs.Add(new UserActionLog
                {
                    ActorId = actor, Kind = "Failed", AttemptId = Guid.CreateVersion7(),
                    InstanceId = command?.InstanceId is { Length: <= 256 } instance ? instance : null,
                    Action = command?.Action is { Length: <= 128 } action ? action : null,
                    CorrelationId = context.TraceIdentifier,
                    Reason = finished ? $"HTTP {context.Response.StatusCode}" : "RequestRejected"
                });
                await db.SaveChangesAsync(context.RequestAborted).ConfigureAwait(false);
            }
        }
    }
}
