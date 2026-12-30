using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Domain.WorkflowTasks;

/// <summary>
/// Records a workflow execution request dispatched to Elsa by <c>WorkflowExecutionRunner</c>.
/// </summary>
public sealed partial class WorkflowTask : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    public const string DefaultStatus = "Running";

    private WorkflowTask() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string WorkflowDefinitionId { get; private set; } = default!;
    public int WorkflowVersion { get; private set; }
    public string WorkflowInstanceId { get; private set; } = default!;
    public string CorrelationId { get; private set; } = default!;
    public string SourceName { get; private set; } = default!;
    public string ObjectType { get; private set; } = default!;
    public string Anchor { get; private set; } = default!;
    public string? Initiator { get; private set; }
    public JsonDocument? Context { get; private set; }
    public string Status { get; private set; } = DefaultStatus;
    public DateTimeOffset StartedAtUtc { get; private set; }

    public static WorkflowTask Create(
        string workflowDefinitionId,
        int workflowVersion,
        string workflowInstanceId,
        string correlationId,
        string sourceName,
        string objectType,
        string anchor,
        string? initiator = null,
        IReadOnlyDictionary<string, object?>? context = null,
        DateTimeOffset? startedAtUtc = null,
        string? status = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowDefinitionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectType);
        ArgumentException.ThrowIfNullOrWhiteSpace(anchor);

        if (workflowVersion <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workflowVersion),
                "WorkflowVersion must be greater than zero.");
        }

        JsonDocument? contextDocument = ToJsonDocument(context);

        var task = new WorkflowTask
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            WorkflowDefinitionId = workflowDefinitionId.Trim(),
            WorkflowVersion = workflowVersion,
            WorkflowInstanceId = workflowInstanceId.Trim(),
            CorrelationId = correlationId.Trim(),
            SourceName = sourceName.Trim(),
            ObjectType = objectType.Trim(),
            Anchor = anchor.Trim(),
            Initiator = string.IsNullOrWhiteSpace(initiator) ? null : initiator.Trim(),
            Context = contextDocument,
            Status = string.IsNullOrWhiteSpace(status) ? DefaultStatus : status.Trim(),
            StartedAtUtc = startedAtUtc ?? DateTimeOffset.UtcNow
        };

        var @event = DomainEvent.Create((id, time) => new WorkflowTaskCreatedDomainEvent(
            EventId: id,
            OccurredOnUtc: time,
            WorkflowDefinitionId: task.WorkflowDefinitionId,
            WorkflowVersion: task.WorkflowVersion,
            WorkflowInstanceId: task.WorkflowInstanceId,
            SourceName: task.SourceName,
            ObjectType: task.ObjectType,
            Anchor: task.Anchor,
            Initiator: task.Initiator,
            Context: context,
            WorkflowCorrelationId: task.CorrelationId));

        task.AddDomainEvent(@event);

        return task;
    }

    public void UpdateStatus(string status)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(status);
        Status = status.Trim();

        var @event = DomainEvent.Create((id, time) => new WorkflowTaskStatusUpdatedDomainEvent(
            EventId: id,
            OccurredOnUtc: time,
            SourceName: SourceName,
            ObjectType: ObjectType,
            WorkflowCorrelationId: CorrelationId,
            WorkflowInstanceId: WorkflowInstanceId,
            Status: status,
            Context: Context
        ));

        AddDomainEvent(@event);
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;

        var @event = DomainEvent.Create((id, time) => new WorkflowTaskDeletedDomainEvent(
            EventId: id,
            OccurredOnUtc: time,
            WorkflowTaskId: Id,
            ReferenceId: ReferenceId,
            WorkflowDefinitionId: WorkflowDefinitionId,
            WorkflowVersion: WorkflowVersion,
            WorkflowInstanceId: WorkflowInstanceId,
            SourceName: SourceName,
            ObjectType: ObjectType,
            WorkflowCorrelationId: CorrelationId,
            DeletedBy: DeletedBy,
            DeletedOnUtc: DeletedOnUtc));

        AddDomainEvent(@event);
    }

    private static JsonDocument? ToJsonDocument(IReadOnlyDictionary<string, object?>? context)
    {
        if (context is null || context.Count == 0)
        {
            return null;
        }

        var filtered = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in context.Where(e => e.Value is not null))
        {
            filtered[entry.Key] = entry.Value!;
        }

        return filtered.Count == 0 ? null : JsonSerializer.SerializeToDocument(filtered);
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"WorkflowTask '{ReferenceId}' has already been deleted.");
        }
    }
}