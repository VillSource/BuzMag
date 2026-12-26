using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Constants;

namespace Villsource.BuzMag.Workflows.Activities;

/// <summary>
/// Elsa task activity that initializes a BuzMag workflow by resolving <c>SourceName</c> and
/// <c>ObjectType</c> from workflow inputs (accepting both lowerCamelCase and UpperCamelCase keys)
/// and saving them into workflow variables named per <see cref="WorkflowInputKeys"/>.
/// </summary>
[Activity(
    Version = 1,
    Namespace = "Villsource.BuzMag.Workflows",
    Category = WorkflowActivityConstants.Category,
    DisplayName = "BuzMag Init Flow",
    Description = "Initializes a BuzMag workflow by saving SourceName and ObjectType from workflow inputs (lowerCamelCase or UpperCamelCase) into workflow variables.",
    Kind = ActivityKind.Task)]
public class BuzMagInitFlowActivity : CodeActivity
{
    [Output(
        DisplayName = "Source Name",
        Description = "Resolved source module name saved to the 'sourceName' workflow variable.")]
    public Output<string?> SourceName { get; set; } = default!;

    [Output(
        DisplayName = "Object Type",
        Description = "Resolved object type saved to the 'objectType' workflow variable.")]
    public Output<string?> ObjectType { get; set; } = default!;

    protected override void Execute(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string? sourceName = TryGetWorkflowInput(context, WorkflowInputKeys.SourceName);
        if (!string.IsNullOrWhiteSpace(sourceName))
        {
            SaveWorkflowVariable(context, WorkflowInputKeys.SourceName, sourceName);
            context.WorkflowExecutionContext.Properties[WorkflowInputKeys.SourceName] = sourceName;
        }

        string? objectType = TryGetWorkflowInput(context, WorkflowInputKeys.ObjectType);
        if (!string.IsNullOrWhiteSpace(objectType))
        {
            SaveWorkflowVariable(context, WorkflowInputKeys.ObjectType, objectType);
            context.WorkflowExecutionContext.Properties[WorkflowInputKeys.ObjectType] = objectType;
        }

        SourceName.Set(context, sourceName);
        ObjectType.Set(context, objectType);
    }

    private static string? TryGetWorkflowInput(ActivityExecutionContext context, string lowerCamelKey)
    {
        var input = context.WorkflowExecutionContext.Input;
        string upperCamelKey = ToUpperCamelCase(lowerCamelKey);

        if (TryGetNonEmptyString(input, lowerCamelKey, out string? value) ||
            TryGetNonEmptyString(input, upperCamelKey, out value))
        {
            return value;
        }

        foreach (var entry in input)
        {
            if (string.Equals(entry.Key, lowerCamelKey, StringComparison.OrdinalIgnoreCase) &&
                entry.Value is string text &&
                !string.IsNullOrWhiteSpace(text))
            {
                return text.Trim();
            }
        }

        return null;
    }

    private static bool TryGetNonEmptyString(
        IDictionary<string, object> input,
        string key,
        out string? result)
    {
        if (input.TryGetValue(key, out object? raw) &&
            raw is string text &&
            !string.IsNullOrWhiteSpace(text))
        {
            result = text.Trim();
            return true;
        }

        result = null;
        return false;
    }

    private static void SaveWorkflowVariable(ActivityExecutionContext context, string variableName, string value)
    {
        var existingVariable = context.WorkflowExecutionContext.Workflow.Variables
            .FirstOrDefault(v => string.Equals(v.Name, variableName, StringComparison.OrdinalIgnoreCase));

        if (existingVariable is not null)
        {
            existingVariable.Set(context.ExpressionExecutionContext, value);
            return;
        }

        var variable = new Variable<string>(variableName, value)
        {
            Id = variableName
        };

        context.WorkflowExecutionContext.Workflow.Variables.Add(variable);
        context.WorkflowExecutionContext.MemoryRegister.Declare(variable);
        variable.Set(context.ExpressionExecutionContext, value);
    }

    private static string ToUpperCamelCase(string key) =>
        string.IsNullOrEmpty(key)
            ? key
            : char.ToUpperInvariant(key[0]) + key[1..];
}
