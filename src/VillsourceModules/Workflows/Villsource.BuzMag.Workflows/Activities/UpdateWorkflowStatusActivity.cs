using Elsa.Common.Multitenancy;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using FSH.Framework.Eventing.Abstractions;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Events;

namespace Villsource.BuzMag.Workflows.Activities;

/// <summary>
/// Elsa task activity that publishes a <see cref="WorkflowStatusUpdatedIntegrationEvent"/>
/// back to the source object owner via channel <c>UpdateWfStatus:{sourceName}:{objectType}</c>.
/// </summary>
[Activity(
    Version = 1,
    Namespace = "Villsource.BuzMag.Workflows",
    Category = WorkflowActivityConstants.Category,
    DisplayName = "Update Workflow Status",
    Description = "Publishes a workflow status update integration event to channel 'UpdateWfStatus:{sourceName}:{objectType}'.",
    Kind = ActivityKind.Task)]
public class UpdateWorkflowStatusActivity : CodeActivity
{
    private const string EventSource = "Workflows";

    [Input(
        DisplayName = "Status",
        Description = "Workflow status to send back to the source owner (e.g., Approved, Cancelled, Returned, Rejected).",
        UIHint = InputUIHints.SingleLine,
        Order = 1)]
    public Input<string> Status { get; set; } = default!;

    [Input(
        DisplayName = "Reason",
        Description = "Optional reason or comment explaining the status update.",
        UIHint = InputUIHints.MultiLine,
        Order = 2)]
    public Input<string?> Reason { get; set; } = default!;

    [Input(
        DisplayName = "Source Name",
        Description = "Optional override for the source module name. Defaults to the 'sourceName' workflow input.",
        UIHint = InputUIHints.SingleLine,
        Order = 3)]
    public Input<string?> SourceName { get; set; } = default!;

    [Input(
        DisplayName = "Object Type",
        Description = "Optional override for the object type. Defaults to the 'objectType' workflow input.",
        UIHint = InputUIHints.SingleLine,
        Order = 4)]
    public Input<string?> ObjectType { get; set; } = default!;

    [Input(
        DisplayName = "Context",
        Description = "Optional key-value context dictionary to include in the status update event.",
        Order = 5)]
    public Input<Dictionary<string, object?>?> Context { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string? status = Status.GetOrDefault(context)?.Trim();
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new InvalidOperationException("Workflow status is required for UpdateWorkflowStatusActivity.");
        }

        string? sourceName = ResolveRequiredValue(
            SourceName.GetOrDefault(context),
            TryGetWorkflowInputString(context, WorkflowInputKeys.SourceName));

        if (string.IsNullOrWhiteSpace(sourceName))
        {
            throw new InvalidOperationException(
                $"SourceName is required for UpdateWorkflowStatusActivity. Provide the SourceName input or start the workflow with '{WorkflowInputKeys.SourceName}'.");
        }

        string? objectType = ResolveRequiredValue(
            ObjectType.GetOrDefault(context),
            TryGetWorkflowInputString(context, WorkflowInputKeys.ObjectType));

        if (string.IsNullOrWhiteSpace(objectType))
        {
            throw new InvalidOperationException(
                $"ObjectType is required for UpdateWorkflowStatusActivity. Provide the ObjectType input or start the workflow with '{WorkflowInputKeys.ObjectType}'.");
        }

        string correlationId = ResolveRequiredValue(
            context.WorkflowExecutionContext.CorrelationId,
            TryGetWorkflowInputString(context, WorkflowInputKeys.CorrelationId))
            ?? context.WorkflowExecutionContext.Id;

        string? reason = Reason.GetOrDefault(context);
        Dictionary<string, object?>? eventContext = Context.GetOrDefault(context);

        string? tenantId = context.GetService<ITenantAccessor>()?.TenantId;
        DateTime occurredOnUtc = context.GetService<TimeProvider>()?.GetUtcNow().UtcDateTime ?? DateTime.UtcNow;
        IEventBus eventBus = context.GetRequiredService<IEventBus>();

        var integrationEvent = new WorkflowStatusUpdatedIntegrationEvent(
            Id: Guid.CreateVersion7(),
            OccurredOnUtc: occurredOnUtc,
            TenantId: tenantId,
            CorrelationId: correlationId,
            Source: EventSource,
            SourceName: sourceName,
            ObjectType: objectType,
            WorkflowDefinitionId: context.WorkflowExecutionContext.Workflow.Identity?.DefinitionId ?? string.Empty,
            WorkflowInstanceId: context.WorkflowExecutionContext.Id,
            Status: status,
            Reason: string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            Context: eventContext);

        await eventBus.PublishAsync(integrationEvent, context.CancellationToken).ConfigureAwait(false);
    }

    private static string? TryGetWorkflowInputString(ActivityExecutionContext context, string key) =>
        context.WorkflowExecutionContext.Input.TryGetValue(key, out object? value)
            ? value as string
            : null;

    private static string? ResolveRequiredValue(string? primary, string? fallback)
    {
        if (!string.IsNullOrWhiteSpace(primary))
        {
            return primary.Trim();
        }

        if (!string.IsNullOrWhiteSpace(fallback))
        {
            return fallback.Trim();
        }

        return null;
    }
}
