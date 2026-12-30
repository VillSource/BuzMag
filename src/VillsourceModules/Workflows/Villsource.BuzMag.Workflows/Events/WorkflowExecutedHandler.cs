using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

namespace Villsource.BuzMag.Workflows.Events;

/// <summary>
/// Handles <see cref="WorkflowExecuted"/> by persisting a <see cref="WorkflowTask"/> record.
/// </summary>
public sealed partial class WorkflowExecutedHandler(
    WorkflowsDbContext dbContext,
    ILogger<WorkflowExecutedHandler> logger)
    : INotificationHandler<WorkflowExecuted>
{
    public async ValueTask Handle(WorkflowExecuted notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.WorkflowCorrelationId);

        var workflowTask = WorkflowTask.Create(
            workflowDefinitionId: notification.WorkflowDefinitionId,
            workflowVersion: notification.WorkflowVersion,
            workflowInstanceId: notification.WorkflowInstanceId,
            correlationId: notification.WorkflowCorrelationId,
            sourceName: notification.SourceName,
            objectType: notification.ObjectType,
            context: notification.Context,
            startedAtUtc: notification.OccurredOnUtc);

        await dbContext.WorkflowTasks.AddAsync(workflowTask, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        LogWorkflowTaskSaved(
            logger,
            workflowTask.Id,
            workflowTask.WorkflowInstanceId,
            workflowTask.WorkflowDefinitionId,
            workflowTask.SourceName,
            workflowTask.ObjectType,
            workflowTask.CorrelationId);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message =
            "Saved WorkflowTask {WorkflowTaskId} for instance {WorkflowInstanceId} ({WorkflowDefinitionId}) {SourceName}/{ObjectType} (CorrelationId: {CorrelationId})")]
    private static partial void LogWorkflowTaskSaved(
        ILogger logger,
        Guid workflowTaskId,
        string workflowInstanceId,
        string workflowDefinitionId,
        string sourceName,
        string objectType,
        string correlationId);
}