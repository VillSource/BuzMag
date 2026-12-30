using FSH.Framework.Core.Domain;
using Mediator;
using System.Text.Json;

namespace Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

public sealed record WorkflowTaskStatusUpdatedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    string SourceName,
    string ObjectType,
    string WorkflowCorrelationId,
    string WorkflowInstanceId,
    string Status,
    JsonDocument? Context) : DomainEvent(EventId, OccurredOnUtc);
