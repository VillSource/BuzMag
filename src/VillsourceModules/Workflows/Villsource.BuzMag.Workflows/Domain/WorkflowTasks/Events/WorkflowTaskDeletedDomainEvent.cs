using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

/// <summary>
/// Domain event raised when a <see cref="WorkflowTask"/> is soft-deleted.
/// </summary>
public sealed record WorkflowTaskDeletedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    Guid WorkflowTaskId,
    string ReferenceId,
    string WorkflowDefinitionId,
    int WorkflowVersion,
    string WorkflowInstanceId,
    string SourceName,
    string ObjectType,
    string WorkflowCorrelationId,
    string? DeletedBy,
    DateTimeOffset? DeletedOnUtc) : DomainEvent(EventId, OccurredOnUtc);
