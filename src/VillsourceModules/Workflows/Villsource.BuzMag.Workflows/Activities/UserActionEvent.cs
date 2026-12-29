using Elsa.Expressions.Contracts;
using Elsa.Expressions.Models;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime.Activities;
using Elsa.Workflows.Runtime.Stimuli;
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
    Description =
        "Waits for a built-in user action (Submit, Approve, Reject, Withdraw, Return) or a custom action (auto-prefixed as 'custom:<action>').",
    Kind = ActivityKind.Trigger)]
public class UserActionEvent()
    : Event(WorkflowActivityConstants.BuildUserActionEventName(UserActionType.Submit))
{
    [Input(
        DisplayName = "Action",
        Description =
            "Built-in user action or custom action name. Built-in values use 'user-action:<action>'; custom values use 'user-action:custom:<action>'.",
        UIHint = InputUIHints.DropDown,
        UIHandler = typeof(UserActionTypeOptionsProvider),
        DefaultValue = nameof(UserActionType.Submit),
        Order = -1)]
    public Input<string> Action { get; set; } = new(nameof(UserActionType.Submit));

    [Input(
        DisplayName = "Metadata",
        Description =
            "JSON metadata used for UI rendering (e.g., icon, color, variant, requiresComment, confirmMessage, fields).",
        UIHint = InputUIHints.JsonEditor,
        UIHandler = typeof(JsonMetadataCodeEditorOptionsProvider),
        DefaultValue = "{}",
        Order = 3)]
    public Input<string?> ActionMetadata { get; set; } = default!;

    protected override async ValueTask<IEnumerable<object>> GetTriggerPayloadsAsync(TriggerIndexingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        string resolvedEventName =
            await ResolveEventNameAsync(context.ExpressionExecutionContext).ConfigureAwait(false);
        return [new EventStimulus(resolvedEventName)];
    }

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.IsTriggerOfWorkflow())
        {
            await CompleteWithPayloadAsync(context).ConfigureAwait(false);
            return;
        }

        string resolvedEventName =
            await ResolveEventNameAsync(context.ExpressionExecutionContext).ConfigureAwait(false);
        var bookmarkMetadata = BuildBookmarkMetadata(context, resolvedEventName);

        var bookmarkArgs = new CreateBookmarkArgs
        {
            Stimulus = new EventStimulus(resolvedEventName),
            Callback = OnResumeAsync,
            AutoBurn = true,
            Metadata = bookmarkMetadata
        };

        context.CreateBookmark(bookmarkArgs);
    }

    private async ValueTask<string> ResolveEventNameAsync(ExpressionExecutionContext context)
    {
        string? action = await EvaluateStringInputAsync(Action, context).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(action))
        {
            action = nameof(UserActionType.Submit);
        }

        return WorkflowActivityConstants.BuildUserActionEventName(action);
    }

    private static async ValueTask<string?> EvaluateStringInputAsync(
        Input<string>? input,
        ExpressionExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (input is null)
        {
            return null;
        }

        var blockReference = input.MemoryBlockReference();
        if (!string.IsNullOrWhiteSpace(blockReference.Id) &&
            context.TryGet(blockReference, out object? rawValue) &&
            rawValue is string evaluated &&
            !string.IsNullOrWhiteSpace(evaluated))
        {
            return evaluated;
        }

        if (input.Expression is not null)
        {
            var evaluator = context.GetRequiredService<IExpressionEvaluator>();
            return await evaluator.EvaluateAsync<string>(input.Expression, context).ConfigureAwait(false);
        }

        return null;
    }

    private static ValueTask OnResumeAsync(ActivityExecutionContext context)
    {
        return CompleteWithPayloadAsync(context);
    }

    private static async ValueTask CompleteWithPayloadAsync(ActivityExecutionContext context)
    {
        object? payload = context.GetWorkflowInput<object>(EventInputWorkflowInputKey);
        context.SetResult(payload);
        await context.CompleteActivityAsync().ConfigureAwait(false);
    }

    private Dictionary<string, string> BuildBookmarkMetadata(ActivityExecutionContext context, string eventName)
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal) { ["eventName"] = eventName };

        string? actionMetadata = ActionMetadata.GetOrDefault(context);
        if (!string.IsNullOrWhiteSpace(actionMetadata))
        {
            metadata["metadata"] = actionMetadata;
        }

        return metadata;
    }
}
