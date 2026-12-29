using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Events;

/// <summary>
/// Updates the tracked document and routes <see cref="WorkflowStatusUpdatedIntegrationEvent"/> messages to keyed
/// <see cref="IWorkflowStatusUpdatedConsumer"/> registrations matching channel
/// <c>UpdateWfStatus:{sourceName}:{objectType}</c>.
/// </summary>
public sealed partial class WorkflowStatusChannelRouter(
    IServiceProvider serviceProvider,
    WorkflowsDbContext db,
    ILogger<WorkflowStatusChannelRouter> logger)
    : IIntegrationEventHandler<WorkflowStatusUpdatedIntegrationEvent>
{
    public async Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        string? tenant = serviceProvider.GetRequiredService<IMultiTenantContextAccessor<AppTenantInfo>>()
            .MultiTenantContext.TenantInfo?.Id;
        if (!string.IsNullOrWhiteSpace(@event.TenantId) && @event.TenantId != tenant)
            throw new InvalidOperationException("Workflow status tenant mismatch.");

        string channel = @event.Channel;
        // Record the status even when the source module has no registered consumer.
        var documents = await db.WorkflowTasks.Where(t => t.InstanceId == @event.WorkflowInstanceId)
            .ToListAsync(ct).ConfigureAwait(false);
        var matching = documents.Where(d => d.CorrelationId == @event.CorrelationId &&
            WorkflowStatusChannels.Build(d.SourceName, d.ObjectType) == channel).ToList();
        if (documents.Count > 0 && matching.Count == 0) return;
        if (matching.Any(d => d.CancelledAtUtc.HasValue || d.BusinessRevision > @event.Revision)) return;
        foreach (var document in matching)
        {
            if (document.BusinessRevision == @event.Revision && document.Status is not null &&
                (@event.Revision > 0 || document.Status == @event.Status))
            {
                if (document.Status != @event.Status) return;
                continue;
            }
            document.RecordStatus(@event.Status, @event.Revision);
        }
        if (matching.Count > 0) await db.SaveChangesAsync(ct).ConfigureAwait(false);

        var consumers = serviceProvider
            .GetKeyedServices<IWorkflowStatusUpdatedConsumer>(channel)
            .ToList();

        if (consumers.Count == 0)
        {
            LogNoConsumersForChannel(logger, channel, @event.Id, @event.CorrelationId, @event.Status);
            return;
        }

        LogRoutingEventToChannel(logger, channel, consumers.Count, @event.Id, @event.CorrelationId, @event.Status);

        foreach (var consumer in consumers)
        {
            string name = consumer.GetType().FullName ?? consumer.GetType().Name;
            // A successful consumer must not be invoked again when a later consumer fails.
            if (await db.StatusDeliveries.AnyAsync(d => d.Consumer == name &&
                (d.EventId == @event.Id || (d.InstanceId == @event.WorkflowInstanceId &&
                    d.Revision > 0 && d.Revision >= @event.Revision)), ct).ConfigureAwait(false)) continue;

            await consumer.HandleAsync(@event, ct).ConfigureAwait(false);
            db.StatusDeliveries.Add(new StatusDelivery
            {
                InstanceId = @event.WorkflowInstanceId, Consumer = name, EventId = @event.Id, Revision = @event.Revision
            });
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No workflow status consumers registered for channel {Channel} (EventId: {EventId}, CorrelationId: {CorrelationId}, Status: {Status})")]
    private static partial void LogNoConsumersForChannel(
        ILogger logger,
        string channel,
        Guid eventId,
        string correlationId,
        string status);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Routing workflow status update event to channel {Channel} ({ConsumerCount} consumer(s), EventId: {EventId}, CorrelationId: {CorrelationId}, Status: {Status})")]
    private static partial void LogRoutingEventToChannel(
        ILogger logger,
        string channel,
        int consumerCount,
        Guid eventId,
        string correlationId,
        string status);
}
