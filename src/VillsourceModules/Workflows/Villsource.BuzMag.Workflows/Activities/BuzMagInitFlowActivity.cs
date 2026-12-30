using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Elsa.Core.Helpers;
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

        string? sourceName = context.TryGetWorkflowInputString(WorkflowInputKeys.SourceName);
        if (!string.IsNullOrWhiteSpace(sourceName))
        {
            context.SaveWorkflowVariable(WorkflowInputKeys.SourceName, sourceName);
            context.WorkflowExecutionContext.Properties[WorkflowInputKeys.SourceName] = sourceName;
        }

        string? objectType = context.TryGetWorkflowInputString(WorkflowInputKeys.ObjectType);
        if (!string.IsNullOrWhiteSpace(objectType))
        {
            context.SaveWorkflowVariable(WorkflowInputKeys.ObjectType, objectType);
            context.WorkflowExecutionContext.Properties[WorkflowInputKeys.ObjectType] = objectType;
        }

        SourceName.Set(context, sourceName);
        ObjectType.Set(context, objectType);
    }
}
