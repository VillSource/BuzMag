using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

namespace Villsource.BuzMag.Workflows.Events;

/// <summary>
/// Handles <see cref="WorkflowTaskCreatedDomainEvent"/> domain events raised when a workflow task is created.
/// </summary>
public sealed partial class WorkflowTaskCreatedHandler(
    ILogger<WorkflowTaskCreatedHandler> logger)
    : INotificationHandler<WorkflowTaskCreatedDomainEvent>
{
    public ValueTask Handle(WorkflowTaskCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        LogWorkflowTaskCreated(
            logger,
            notification.WorkflowInstanceId,
            notification.WorkflowDefinitionId,
            notification.WorkflowVersion,
            notification.SourceName,
            notification.ObjectType,
            notification.WorkflowCorrelationId);

        return ValueTask.CompletedTask;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message =
            "Handled WorkflowTaskCreatedDomainEvent for instance {WorkflowInstanceId} ({WorkflowDefinitionId} v{WorkflowVersion}) {SourceName}/{ObjectType} (CorrelationId: {CorrelationId})")]
    private static partial void LogWorkflowTaskCreated(
        ILogger logger,
        string workflowInstanceId,
        string workflowDefinitionId,
        int workflowVersion,
        string sourceName,
        string objectType,
        string correlationId);
}