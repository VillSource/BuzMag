using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Mediator;
using Villsource.BuzMag.Elsa.Core.Helpers;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Activities;

[Activity(Version = 1, Namespace = "Villsource.BuzMag.Workflows", Category = WorkflowActivityConstants.Category,
    DisplayName = "Notify For Action",
    Description = "Assign a document and bind TaskId to the following User Action waits.",
    Kind = ActivityKind.Task)]
public sealed class NotifyForAction : CodeActivity
{

    [Input(
        DisplayName = "Actor Type",
        Description = "Resolve actor related from actor id.",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(UserActorTypeOptionsProvider),
        DefaultValue = nameof(UserActorType.DirectManager),
        Order = 1)]
    public Input<string> ActorType { get; set; } = new(nameof(UserActorType.DirectManager));


    [Input(
        DisplayName = "Actor Id",
        Description = "(optional) let it empty to reference owner.",
        UIHint = InputUIHints.SingleLine,
        Order = 2)]
    public Input<string?> ActorId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string actorType = ActorType.Get(context);
        string? actorId = ActorId.GetOrDefault(context);
        if (string.IsNullOrWhiteSpace(actorId))
        {
            actorId = context.TryResolveWorkflowValue(WorkflowInputKeys.Anchor);
        }

        string workflowInstanceId = context.WorkflowExecutionContext.Id;
        string? correlationId = context.WorkflowExecutionContext.CorrelationId;

        var sender = context.GetRequiredService<ISender>();
        var request = new NotifyForActionRequested(
            ActorType: actorType,
            ActorId: actorId,
            WorkflowInstanceId: workflowInstanceId,
            CorrelationId: correlationId);

        await sender.Send(request, context.CancellationToken).ConfigureAwait(false);
    }
}