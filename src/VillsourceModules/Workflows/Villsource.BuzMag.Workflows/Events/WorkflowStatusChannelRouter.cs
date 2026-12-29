using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.Events;

namespace Villsource.BuzMag.Workflows.Events;

/// <summary>
/// Routes <see cref="WorkflowStatusUpdatedIntegrationEvent"/> messages to keyed
/// <see cref="IWorkflowStatusUpdatedConsumer"/> registrations matching channel
/// <c>UpdateWfStatus:{sourceName}:{objectType}</c>.
/// </summary>
public sealed partial class WorkflowStatusChannelRouter(
    IServiceProvider serviceProvider,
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
