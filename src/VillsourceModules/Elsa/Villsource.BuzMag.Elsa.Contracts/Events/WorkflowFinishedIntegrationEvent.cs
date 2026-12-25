using FSH.Framework.Eventing.Abstractions;

namespace Villsource.BuzMag.Elsa.Contracts.Events;

public record WorkflowFinishedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string ObjectId,
    string InstanceId,
    string WorkflowName,
    string Result,
    Dictionary<string,object>? Context = null) : IIntegrationEvent;