using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks.Events;

namespace Villsource.BuzMag.Workflows.Activities;

/// <summary>
/// Elsa task activity that extracts object status update data from the workflow
/// and publishes <see cref="WorkflowTaskStatusUpdatedDomainEvent"/> via Mediator.
/// </summary>
[Activity(
    Version = 1,
    Namespace = "Villsource.BuzMag.Workflows",
    Category = WorkflowActivityConstants.Category,
    DisplayName = "Update Object Status",
    Description =
        "Publishes an object status update integration event to channel 'UpdateWfStatus:{sourceName}:{objectType}'.",
    Kind = ActivityKind.Task)]
public class UpdateObjectStatusActivity : CodeActivity
{
    [Input(
        DisplayName = "Status",
        Description =
            "Workflow status to send back to the source owner (e.g., Submitted, Approved, Rejected, Withdrawn, Returned, Cancelled).",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(WorkflowStatusOptionsProvider),
        DefaultValue = nameof(WorkflowStatusType.Approved),
        Order = 1)]
    public Input<string> Status { get; set; } = new(nameof(WorkflowStatusType.Approved));

    [Input(
        DisplayName = "Context",
        Description = "Optional key-value context dictionary to include in the status update event.",
        Order = 3)]
    public Input<Dictionary<string, object?>?> Context { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var status = Status.Get(context);
        var eventContext = Context.GetOrDefault(context);
        string workflowInstanceId = context.WorkflowExecutionContext.Id;

        var workflowTaskService = context.GetRequiredService<IWorkflowTaskService>();
        await workflowTaskService.UpdateStatusAsync(
            workflowInstanceId: workflowInstanceId,
            status: status,
            context: eventContext,
            cancellationToken: context.CancellationToken).ConfigureAwait(false);
    }
}