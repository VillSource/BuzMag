using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

/// <summary>
/// Domain event raised when a <see cref="WorkflowTask"/> is created after a published Elsa workflow instance starts.
/// </summary>
public sealed record WorkflowTaskCreatedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string WorkflowDefinitionId,
    int WorkflowVersion,
    string WorkflowInstanceId,
    string SourceName,
    string ObjectType,
    string Anchor,
    string? Initiator,
    IReadOnlyDictionary<string, object?>? Context,
    string WorkflowCorrelationId) : DomainEvent(EventId, OccurredOnUtc);
