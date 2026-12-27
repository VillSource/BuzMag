using FSH.Framework.Eventing.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Data;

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

        string channel = @event.Channel;
        // Record the status even when the source module has no registered consumer.
        var documents = await db.Tasks.Where(t => t.InstanceId == @event.WorkflowInstanceId &&
            t.CorrelationId == @event.CorrelationId && t.CancelledAtUtc == null)
            .ToListAsync(ct).ConfigureAwait(false);
        bool changed = false;
        foreach (var document in documents)
        {
            if (WorkflowStatusChannels.Build(document.SourceName, document.ObjectType) != channel ||
                document.Status == @event.Status) continue;

            document.RecordStatus(@event.Status);
            changed = true;
        }
        if (changed) await db.SaveChangesAsync(ct).ConfigureAwait(false);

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
            await consumer.HandleAsync(@event, ct).ConfigureAwait(false);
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
