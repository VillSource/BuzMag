using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

/// <summary>
/// Domain event published after a published Elsa workflow instance has been created and started.
/// </summary>
public sealed record WorkflowExecuted(
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string WorkflowDefinitionId,
    int WorkflowVersion,
    string WorkflowInstanceId,
    string SourceName,
    string ObjectType,
    IReadOnlyDictionary<string, object?>? Context,
    string WorkflowCorrelationId) : DomainEvent(EventId, OccurredOnUtc);
