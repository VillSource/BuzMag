namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// Consumes <see cref="WorkflowStatusUpdatedIntegrationEvent"/> messages routed to a specific
/// <c>UpdateWfStatus:{sourceName}:{objectType}</c> channel.
/// </summary>
public interface IWorkflowStatusUpdatedConsumer
{
    Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent integrationEvent, CancellationToken ct = default);
}
