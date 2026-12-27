using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Web.Realtime;
using FSH.Modules.Notifications.Data;
using FSH.Modules.Notifications.Domain;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Contracts.Events;

namespace FSH.Modules.Notifications.IntegrationEventHandlers;

public sealed class UserActionWorkflowWaitedHandler(
    NotificationsDbContext db, IHubContext<AppHub> hub,
    IMultiTenantContextAccessor<AppTenantInfo> tenant) : IIntegrationEventHandler<UserActionWorkflowWaited>
{
    public async Task HandleAsync(UserActionWorkflowWaited @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (string.IsNullOrWhiteSpace(@event.TenantId) || tenant.MultiTenantContext.TenantInfo?.Id != @event.TenantId)
            throw new InvalidOperationException("Workflow assignment tenant mismatch.");

        // The assignment ID doubles as the inbox primary key, including on redelivery.
        if (await db.Notifications.AnyAsync(x => x.Id == @event.Id, ct).ConfigureAwait(false))
            return;

        var item = Notification.Create(@event.AssigneeUserId.ToString(), "workflow.task", @event.Title,
            @event.Message, @event.SourceUrl, @event.Source, new { taskId = @event.TaskId, assignmentId = @event.Id, workflowInstanceId = @event.WorkflowInstanceId });
        db.Entry(item).Property(x => x.Id).CurrentValue = @event.Id;
        db.Notifications.Add(item);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        await hub.Clients.Group($"user:{item.UserId}").SendAsync("NotificationCreated", new
        {
            item.Id, item.Type, item.Title, item.Body, item.Link, item.Source, item.CreatedAtUtc
        }, ct).ConfigureAwait(false);
    }
}
