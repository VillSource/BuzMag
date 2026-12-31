using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities;

[Activity(
    Namespace = ApprovalActivityConstants.Namespace,
    Category = ApprovalActivityConstants.Category,
    Version = 1,
    DisplayName = "Read Payload",
    Description = "Reads a typed field from the Approval Document's JSON payload using a dot-separated path (e.g., 'totalAmount' or 'leave.totalUnits')."
)]
public sealed class ReadPayload : CodeActivity<object?>
{
    [Input(
        DisplayName = "Path",
        Description = "Dot-separated JSON path into the approval document payload (e.g., 'totalAmount' or 'leave.totalUnits').",
        UIHint = InputUIHints.SingleLine,
        Order = 1)]
    public Input<string> Path { get; set; } = default!;

    [Input(
        DisplayName = "Value Type",
        Description = "Target CLR type to convert the extracted value into.",
        UIHint = InputUIHints.DropDown,
        DefaultValue = PayloadValueType.String,
        Order = 2)]
    public Input<PayloadValueType> ValueType { get; set; } = new(PayloadValueType.String);

    [Input(
        DisplayName = "Default Value (Optional)",
        Description = "Fallback value returned when the path is missing or null.",
        Order = 3)]
    public Input<object?> DefaultValue { get; set; } = default!;

    [Output(Description = "True when the JSON path existed and contained a non-null value.")]
    public Output<bool> Found { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IApprovalRuntimeBridge bridge = context.GetRequiredService<IApprovalRuntimeBridge>();
        string path = WorkflowJsonHelper.RequireNonEmpty(Path.GetOrDefault(context), nameof(Path));
        PayloadValueType valueType = ValueType.GetOrDefault(context);
        object? defaultValue = DefaultValue.GetOrDefault(context);

        (bool found, object? value) = await bridge
            .ReadPayloadFieldAsync(
                context.WorkflowExecutionContext.Id,
                path,
                valueType,
                defaultValue,
                context.CancellationToken)
            .ConfigureAwait(false);

        Found.Set(context, found);
        context.SetResult(value);
    }
}
