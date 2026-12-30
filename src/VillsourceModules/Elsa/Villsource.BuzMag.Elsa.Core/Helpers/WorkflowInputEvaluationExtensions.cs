using Elsa.Expressions.Contracts;
using Elsa.Expressions.Models;
using Elsa.Extensions;
using Elsa.Workflows.Models;

namespace Villsource.BuzMag.Elsa.Core.Helpers;

/// <summary>
/// Helpers for evaluating Elsa <see cref="Input{T}"/> expressions against an <see cref="ExpressionExecutionContext"/>.
/// </summary>
public static class WorkflowInputEvaluationExtensions
{
    /// <summary>
    /// Evaluates a string <see cref="Input{T}"/> against an <see cref="ExpressionExecutionContext"/>,
    /// reading from its memory block reference first and falling back to <see cref="IExpressionEvaluator"/>.
    /// </summary>
    public static ValueTask<string?> EvaluateStringInputAsync(
        this ExpressionExecutionContext context,
        Input<string>? input)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (input is null)
        {
            return ValueTask.FromResult<string?>(null);
        }

        if (TryGetEvaluatedBlockValue(context, input, out string? evaluated))
        {
            return ValueTask.FromResult<string?>(evaluated);
        }

        if (input.Expression is null)
        {
            return ValueTask.FromResult<string?>(null);
        }

        IExpressionEvaluator evaluator = context.GetRequiredService<IExpressionEvaluator>();
        return evaluator.EvaluateAsync<string>(input.Expression, context);
    }

    private static bool TryGetEvaluatedBlockValue(
        ExpressionExecutionContext context,
        Input<string> input,
        out string? value)
    {
        MemoryBlockReference blockReference = input.MemoryBlockReference();
        if (!string.IsNullOrWhiteSpace(blockReference.Id) &&
            context.TryGet(blockReference, out object? rawValue) &&
            rawValue is string evaluated &&
            !string.IsNullOrWhiteSpace(evaluated))
        {
            value = evaluated;
            return true;
        }

        value = null;
        return false;
    }
}
