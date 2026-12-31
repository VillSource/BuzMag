using System.Security.Cryptography;
using System.Text;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Web.Realtime;
using FSH.Modules.Notifications.Data;
using FSH.Modules.Notifications.Domain;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Events;

namespace FSH.Modules.Notifications.IntegrationEventHandlers;

public sealed class ApprovalReviewerAssignedHandler(
    NotificationsDbContext db,
    IHubContext<AppHub> hub,
    IMultiTenantContextAccessor<AppTenantInfo> tenant) : IIntegrationEventHandler<ApprovalReviewerAssignedIntegrationEvent>
{
    public async Task HandleAsync(ApprovalReviewerAssignedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (string.IsNullOrWhiteSpace(@event.TenantId) || tenant.MultiTenantContext.TenantInfo?.Id != @event.TenantId)
            throw new InvalidOperationException("Approval review notification tenant mismatch.");

        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes($"approval.review:{@event.TenantId}:{@event.Id:D}"));
        var inboxId = new Guid(digest.AsSpan(0, 16));
        if (await db.Notifications.AnyAsync(x => x.Id == inboxId || x.Id == @event.Id, ct).ConfigureAwait(false))
            return;

        var item = Notification.Create(
            @event.ReviewerUserId,
            "approval.review",
            @event.Title,
            @event.Message,
            @event.SourceUrl,
            @event.Source,
            new
            {
                documentRefId = @event.DocumentRefId,
                stageRefId = @event.StageRefId,
                reviewRefId = @event.ReviewRefId,
                workflowInstanceId = @event.WorkflowInstanceId
            });

        await ApprovalNotificationPersistenceHelper.SaveAndPushAsync(db, hub, item, inboxId, ct).ConfigureAwait(false);
    }
}

public sealed class ApprovalNoticeRequestedHandler(
    NotificationsDbContext db,
    IHubContext<AppHub> hub,
    IMultiTenantContextAccessor<AppTenantInfo> tenant) : IIntegrationEventHandler<ApprovalNoticeRequestedIntegrationEvent>
{
    public async Task HandleAsync(ApprovalNoticeRequestedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (string.IsNullOrWhiteSpace(@event.TenantId) || tenant.MultiTenantContext.TenantInfo?.Id != @event.TenantId)
            throw new InvalidOperationException("Approval notice notification tenant mismatch.");

        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes($"approval.notice:{@event.TenantId}:{@event.Id:D}"));
        var inboxId = new Guid(digest.AsSpan(0, 16));
        if (await db.Notifications.AnyAsync(x => x.Id == inboxId || x.Id == @event.Id, ct).ConfigureAwait(false))
            return;

        var item = Notification.Create(
            @event.RecipientUserId,
            "approval.notice",
            @event.Title,
            @event.Message,
            @event.SourceUrl,
            @event.Source,
            new
            {
                documentRefId = @event.DocumentRefId
            });

        await ApprovalNotificationPersistenceHelper.SaveAndPushAsync(db, hub, item, inboxId, ct).ConfigureAwait(false);
    }
}

internal static class ApprovalNotificationPersistenceHelper
{
    public static async Task SaveAndPushAsync(
        NotificationsDbContext db,
        IHubContext<AppHub> hub,
        Notification item,
        Guid inboxId,
        CancellationToken ct)
    {
        db.Entry(item).Property(x => x.Id).CurrentValue = inboxId;
        db.Notifications.Add(item);
        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            db.Entry(item).State = EntityState.Detached;
            if (await db.Notifications.AnyAsync(x => x.Id == inboxId, ct).ConfigureAwait(false))
                return;
            throw;
        }

        await hub.Clients.Group($"user:{item.UserId}").SendAsync("NotificationCreated", new
        {
            item.Id,
            item.Type,
            item.Title,
            item.Body,
            item.Link,
            item.Source,
            item.CreatedAtUtc
        }, ct).ConfigureAwait(false);
    }
}
