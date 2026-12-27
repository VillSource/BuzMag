using Elsa.Common.Multitenancy;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using FSH.Framework.Eventing.Abstractions;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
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
    DisplayName = "Update Object Status",
    Description = "Publishes an object status update integration event to channel 'UpdateWfStatus:{sourceName}:{objectType}'.",
    Kind = ActivityKind.Task)]
public class UpdateObjectStatusActivity : CodeActivity
{
    private const string EventSource = "Workflows";

    [Input(
        DisplayName = "Status",
        Description = "Workflow status to send back to the source owner (e.g., Submitted, Approved, Rejected, Withdrawn, Returned, Cancelled).",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(WorkflowStatusOptionsProvider),
        DefaultValue = nameof(WorkflowStatusType.Approved),
        Order = 1)]
    public Input<string> Status { get; set; } = new(nameof(WorkflowStatusType.Approved));

    [Input(
        DisplayName = "Reason",
        Description = "Optional reason or comment explaining the status update.",
        UIHint = InputUIHints.MultiLine,
        Order = 2)]
    public Input<string?> Reason { get; set; } = default!;

    [Input(
        DisplayName = "Context",
        Description = "Optional key-value context dictionary to include in the status update event.",
        Order = 3)]
    public Input<Dictionary<string, object?>?> Context { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string? status = Status.GetOrDefault(context)?.Trim();
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new InvalidOperationException("Workflow status is required for UpdateObjectStatusActivity.");
        }

        string? sourceName = TryResolveWorkflowValue(context, WorkflowInputKeys.SourceName)
            ?? TryGetWorkflowPropertyString(context, "documentSource");
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            throw new InvalidOperationException(
                $"SourceName is required for UpdateObjectStatusActivity. Set workflow input, variable, or property '{WorkflowInputKeys.SourceName}'.");
        }

        string? objectType = TryResolveWorkflowValue(context, WorkflowInputKeys.ObjectType)
            ?? TryGetWorkflowPropertyString(context, "documentType");
        if (string.IsNullOrWhiteSpace(objectType))
        {
            throw new InvalidOperationException(
                $"ObjectType is required for UpdateObjectStatusActivity. Set workflow input, variable, or property '{WorkflowInputKeys.ObjectType}'.");
        }

        string correlationId = ResolveRequiredValue(
            context.WorkflowExecutionContext.CorrelationId,
            TryResolveWorkflowValue(context, WorkflowInputKeys.CorrelationId))
            ?? context.WorkflowExecutionContext.Id;

        string? reason = Reason.GetOrDefault(context);
        Dictionary<string, object?>? eventContext = Context.GetOrDefault(context);

        string? tenantId = context.GetService<ITenantAccessor>()?.TenantId;
        DateTime occurredOnUtc = context.GetService<TimeProvider>()?.GetUtcNow().UtcDateTime ?? DateTime.UtcNow;
        IEventBus eventBus = context.GetRequiredService<IEventBus>();

        // Elsa persists these properties across waits. Order by workflow execution, not delivery time.
        const string revisionKey = "buzmag:business-revision";
        var properties = context.WorkflowExecutionContext.Properties;
        long revision = properties.TryGetValue(revisionKey, out var previous)
            ? checked(long.Parse(previous.ToString()!, System.Globalization.CultureInfo.InvariantCulture) + 1)
            : 1;
        properties[revisionKey] = revision;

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
            Context: eventContext,
            Revision: revision);

        await eventBus.PublishAsync(integrationEvent, context.CancellationToken).ConfigureAwait(false);
    }

    internal static string? TryResolveWorkflowValue(ActivityExecutionContext context, string key) =>
        TryGetWorkflowInputString(context, key)
        ?? TryGetWorkflowVariableString(context, key)
        ?? TryGetWorkflowPropertyString(context, key);

    private static string? TryGetWorkflowPropertyString(ActivityExecutionContext context, string key)
    {
        if (context.WorkflowExecutionContext.Properties.TryGetValue(key, out object? directValue) &&
            directValue is string directText &&
            !string.IsNullOrWhiteSpace(directText))
        {
            return directText.Trim();
        }

        foreach (var entry in context.WorkflowExecutionContext.Properties)
        {
            if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase) &&
                entry.Value is string text &&
                !string.IsNullOrWhiteSpace(text))
            {
                return text.Trim();
            }
        }

        return null;
    }

    private static string? TryGetWorkflowInputString(ActivityExecutionContext context, string key)
    {
        if (context.WorkflowExecutionContext.Input.TryGetValue(key, out object? directValue) &&
            directValue is string directText &&
            !string.IsNullOrWhiteSpace(directText))
        {
            return directText.Trim();
        }

        foreach (var entry in context.WorkflowExecutionContext.Input)
        {
            if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase) &&
                entry.Value is string text &&
                !string.IsNullOrWhiteSpace(text))
            {
                return text.Trim();
            }
        }

        return null;
    }

    private static string? TryGetWorkflowVariableString(ActivityExecutionContext context, string key)
    {
        object? directValue = context.GetVariable<object>(key);
        if (directValue is string directText && !string.IsNullOrWhiteSpace(directText))
        {
            return directText.Trim();
        }

        var matchingVariable = context.WorkflowExecutionContext.Workflow.Variables
            .FirstOrDefault(v => string.Equals(v.Name, key, StringComparison.OrdinalIgnoreCase));

        if (matchingVariable is not null &&
            matchingVariable.TryGet(context.ExpressionExecutionContext, out object? varValue) &&
            varValue is string varText &&
            !string.IsNullOrWhiteSpace(varText))
        {
            return varText.Trim();
        }

        return null;
    }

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
