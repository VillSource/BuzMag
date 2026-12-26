using Microsoft.Extensions.DependencyInjection;

namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// Dependency injection helpers for subscribing module consumers to workflow status update channels.
/// </summary>
public static class WorkflowStatusConsumerExtensions
{
    /// <summary>
    /// Registers <typeparamref name="TConsumer"/> to handle <see cref="WorkflowStatusUpdatedIntegrationEvent"/>
    /// messages routed to channel <c>UpdateWfStatus:{sourceName}:{objectType}</c>.
    /// </summary>
    public static IServiceCollection AddWorkflowStatusConsumer<TConsumer>(
        this IServiceCollection services,
        string sourceName,
        string objectType)
        where TConsumer : class, IWorkflowStatusUpdatedConsumer
    {
        ArgumentNullException.ThrowIfNull(services);

        string channel = WorkflowStatusChannels.Build(sourceName, objectType);
        services.AddKeyedScoped<IWorkflowStatusUpdatedConsumer, TConsumer>(channel);

        return services;
    }
}
