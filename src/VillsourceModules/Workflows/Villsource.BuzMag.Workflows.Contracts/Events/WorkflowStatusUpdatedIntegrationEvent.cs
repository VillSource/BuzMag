using FSH.Framework.Eventing.Abstractions;

namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// Integration event published by a workflow to notify the source object owner
/// of a workflow status update (e.g., Approved, Cancelled, Returned).
/// Routed to consumers subscribed to <see cref="Channel"/> (<c>UpdateWfStatus:{sourceName}:{objectType}</c>).
/// </summary>
public sealed record WorkflowStatusUpdatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string SourceName,
    string ObjectType,
    string WorkflowDefinitionId,
    string WorkflowInstanceId,
    string Status,
    string? Reason = null,
    IReadOnlyDictionary<string, object?>? Context = null,
    long Revision = 0) : IIntegrationEvent
{
    /// <summary>
    /// Normalized channel key derived from <see cref="SourceName"/> and <see cref="ObjectType"/>.
    /// </summary>
    public string Channel => WorkflowStatusChannels.Build(SourceName, ObjectType);
}
