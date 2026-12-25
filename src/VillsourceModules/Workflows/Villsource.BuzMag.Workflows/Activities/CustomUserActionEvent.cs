using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Workflows.Constants;

namespace Villsource.BuzMag.Workflows.Activities;

/// <summary>
/// Elsa event activity representing a custom BuzMag user action where the event name
/// is derived from <see cref="ActionName"/> using the fixed format <c>user-action:&lt;action-name&gt;</c>.
/// </summary>
[Activity(
    Version = 1,
    Namespace = "Villsource.BuzMag.Workflows",
    Category = WorkflowActivityConstants.Category,
    DisplayName = "Custom User Action",
    Description = "Waits for a custom user action event with fixed event name format 'user-action:custom:<action-name>'.",
    Kind = ActivityKind.Trigger)]
public class CustomUserActionEvent : UserActionActivityBase
{
    private const string DefaultActionName = "custom";

    public CustomUserActionEvent()
        : base(WorkflowActivityConstants.BuildCustomUserActionEventName(DefaultActionName))
    {
    }

    [Input(
        DisplayName = "Action Name",
        Description = "The custom user action name. Automatically formatted as 'user-action:custom:<action-name>'.",
        UIHint = InputUIHints.SingleLine,
        DefaultValue = DefaultActionName,
        Order = -1)]
    public Input<string> ActionName { get; set; } = new(DefaultActionName);

    protected override async ValueTask<string> ResolveEventNameAsync(
        global::Elsa.Expressions.Models.ExpressionExecutionContext context)
    {
        string? actionName = await EvaluateStringInputAsync(ActionName, context).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(actionName))
        {
            actionName = DefaultActionName;
        }

        return WorkflowActivityConstants.BuildCustomUserActionEventName(actionName);
    }
}
