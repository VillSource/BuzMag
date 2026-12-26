using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Activities;

/// <summary>
/// Elsa event activity representing a BuzMag user action. Built-in actions
/// (Submit, Approve, Reject, Withdraw, Return) resolve to <c>user-action:&lt;action&gt;</c>;
/// any other string value resolves as a custom action <c>user-action:custom:&lt;action&gt;</c>.
/// </summary>
[Activity(
    Version = 1,
    Namespace = "Villsource.BuzMag.Workflows",
    Category = WorkflowActivityConstants.Category,
    DisplayName = "User Action",
    Description = "Waits for a built-in user action (Submit, Approve, Reject, Withdraw, Return) or a custom action (auto-prefixed as 'custom:<action>').",
    Kind = ActivityKind.Trigger)]
public class UserActionEvent : UserActionActivityBase
{
    public UserActionEvent()
        : base(WorkflowActivityConstants.BuildUserActionEventName(UserActionType.Submit))
    {
    }

    [Input(
        DisplayName = "Action",
        Description = "Built-in user action or custom action name. Built-in values use 'user-action:<action>'; custom values use 'user-action:custom:<action>'.",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(UserActionTypeOptionsProvider),
        DefaultValue = nameof(UserActionType.Submit),
        Order = -1)]
    public Input<string> Action { get; set; } = new(nameof(UserActionType.Submit));

    protected override async ValueTask<string> ResolveEventNameAsync(
        global::Elsa.Expressions.Models.ExpressionExecutionContext context)
    {
        string? action = await EvaluateStringInputAsync(Action, context).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(action))
        {
            action = nameof(UserActionType.Submit);
        }

        return WorkflowActivityConstants.BuildUserActionEventName(action);
    }
}
