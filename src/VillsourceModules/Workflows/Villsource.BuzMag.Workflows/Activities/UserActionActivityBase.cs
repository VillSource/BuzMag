using Elsa.Expressions.Contracts;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime.Activities;
using Elsa.Workflows.Runtime.Stimuli;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;

namespace Villsource.BuzMag.Workflows.Activities;

/// <summary>
/// Base event activity containing shared UI rendering metadata fields, trigger indexing,
/// and thread-safe bookmark execution for BuzMag user actions.
/// </summary>
public abstract class UserActionActivityBase : Event
{
    protected UserActionActivityBase(string eventName)
        : base(eventName)
    {
    }

    [Input(
        DisplayName = "Metadata",
        Description = "JSON metadata used for UI rendering (e.g., icon, color, variant, requiresComment, confirmMessage, fields).",
        UIHint = InputUIHints.JsonEditor,
        UIHandler = typeof(JsonMetadataCodeEditorOptionsProvider),
        DefaultValue = "{}",
        Order = 3)]
    public Input<string?> ActionMetadata { get; set; } = default!;

    [Input(DisplayName = "Actor rule", Description = "Leave blank for built-in defaults, or use Owner, Initiator, OwnerOrInitiator, Reviewer or Permission:<name>. Custom actions require a rule.")]
    public Input<string?> ActorRule { get; set; } = default!;

    [Input(DisplayName = "Task ID", Description = "Bind the TaskId output from Notify For Action. Leave unset for ordinary events.")]
    public Input<string?> TaskId { get; set; } = default!;

    protected abstract ValueTask<string> ResolveEventNameAsync(
        global::Elsa.Expressions.Models.ExpressionExecutionContext context);

    protected override async ValueTask<IEnumerable<object>> GetTriggerPayloadsAsync(TriggerIndexingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        string resolvedEventName = await ResolveEventNameAsync(context.ExpressionExecutionContext).ConfigureAwait(false);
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

        string resolvedEventName = await ResolveEventNameAsync(context.ExpressionExecutionContext).ConfigureAwait(false);
        var bookmarkMetadata = BuildBookmarkMetadata(context, resolvedEventName);

        if (TaskId is not null)
        {
            // Fail closed on a broken designer binding. Never fall back to a public event.
            if (!Guid.TryParse(TaskId.GetOrDefault(context), out var id) || id == Guid.Empty)
                throw new InvalidOperationException("The task binding must resolve to a valid TaskId.");

            bookmarkMetadata["taskId"] = id.ToString();
            context.SetProperty("taskId", id.ToString());
            context.WorkflowExecutionContext.Properties[$"task-wait:{id}"] = true;
        }

        var bookmarkArgs = new CreateBookmarkArgs
        {
            Stimulus = new EventStimulus(resolvedEventName),
            Callback = OnResumeAsync,
            AutoBurn = true,
            IncludeActivityInstanceId = bookmarkMetadata.ContainsKey("taskId"),
            Metadata = bookmarkMetadata
        };

        context.CreateBookmark(bookmarkArgs);
    }

    protected static async ValueTask<string?> EvaluateStringInputAsync(
        Input<string>? input,
        global::Elsa.Expressions.Models.ExpressionExecutionContext context)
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
        if (Guid.TryParse(context.GetProperty<string>("taskId"), out var taskId))
        {
            // Persist the receipt with the Elsa state so a crash after resume is recoverable.
            context.WorkflowExecutionContext.Properties[$"task-response:{taskId}"] = true;
        }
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
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["eventName"] = eventName
        };

        if (ActorRule.GetOrDefault(context)?.Trim() is { Length: > 0 } rule)
        {
            metadata["actorRule"] = rule;
        }

        string? actionMetadata = ActionMetadata.GetOrDefault(context);
        if (!string.IsNullOrWhiteSpace(actionMetadata))
        {
            metadata["metadata"] = actionMetadata;
        }

        return metadata;
    }
}
