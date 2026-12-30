using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Memory;

namespace Villsource.BuzMag.Elsa.Core.Helpers;

/// <summary>
/// Allocation-minimal helpers for reading and persisting Elsa workflow variables on <see cref="ActivityExecutionContext"/>.
/// </summary>
public static class WorkflowVariableExtensions
{
    /// <summary>
    /// Resolves a non-empty trimmed string from workflow variables (exact match first, then case-insensitive).
    /// </summary>
    public static string? TryGetWorkflowVariableString(this ActivityExecutionContext context, string key)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return TryGetVariableStringCore(context, key);
    }

    /// <summary>
    /// Updates an existing workflow variable (matched case-insensitively by name) or declares and sets
    /// a new <see cref="Variable{T}"/> of type <see cref="string"/> on the current workflow.
    /// </summary>
    public static void SaveWorkflowVariable(this ActivityExecutionContext context, string variableName, string value)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(variableName);

        ICollection<Variable> variables = context.WorkflowExecutionContext.Workflow.Variables;
        Variable? existingVariable = FindVariable(variables, variableName);

        if (existingVariable is not null)
        {
            existingVariable.Set(context.ExpressionExecutionContext, value);
            return;
        }

        Variable<string> variable = new(variableName, value)
        {
            Id = variableName
        };

        variables.Add(variable);
        context.WorkflowExecutionContext.MemoryRegister.Declare(variable);
        variable.Set(context.ExpressionExecutionContext, value);
    }

    internal static string? TryGetVariableStringCore(ActivityExecutionContext context, string key)
    {
        object? directValue = context.GetVariable<object>(key);
        if (WorkflowContextValueExtensions.TryNormalizeNonEmptyString(directValue, out string? directText))
        {
            return directText;
        }

        Variable? matchingVariable = FindVariable(context.WorkflowExecutionContext.Workflow.Variables, key);
        if (matchingVariable is not null &&
            matchingVariable.TryGet(context.ExpressionExecutionContext, out object? varValue) &&
            WorkflowContextValueExtensions.TryNormalizeNonEmptyString(varValue, out string? varText))
        {
            return varText;
        }

        return null;
    }

    private static Variable? FindVariable(ICollection<Variable> variables, string name)
    {
        if (variables.Count == 0)
        {
            return null;
        }

        return variables is IList<Variable> list
            ? FindVariableInList(list, name)
            : FindVariableInCollection(variables, name);
    }

    private static Variable? FindVariableInList(IList<Variable> variables, string name)
    {
        for (int i = 0; i < variables.Count; i++)
        {
            Variable candidate = variables[i];
            if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    private static Variable? FindVariableInCollection(ICollection<Variable> variables, string name)
    {
        using IEnumerator<Variable> enumerator = variables.GetEnumerator();
        while (enumerator.MoveNext())
        {
            Variable candidate = enumerator.Current;
            if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }
}
