using Microsoft.SemanticKernel;
using System.Text.Json;

namespace Ai.console;

// ReSharper disable once UnusedType.Global
#pragma warning disable CA1515
public sealed class ConsoleToolTraceFilter : IFunctionInvocationFilter
{
    public async Task OnFunctionInvocationAsync(FunctionInvocationContext context, Func<FunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        
        var args = string.Join(", ", context.Arguments.Select(a => $"{a.Key}={a.Value}"));
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"[TOOL CALL] {context.Function.Name}({args})");
        Console.ResetColor();

        await next(context);

        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"[TOOL RESULT] {context.Result}");
        Console.ResetColor();
    }
}


#pragma warning disable CA2000
public sealed class DeepSeekReasoningHandler : DelegatingHandler
{
    public DeepSeekReasoningHandler() : base(new HttpClientHandler()) { }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("choices", out var choices) &&
                choices.GetArrayLength() > 0 &&
                choices[0].TryGetProperty("message", out var msg) &&
                msg.TryGetProperty("reasoning_content", out var reasoning) &&
                reasoning.ValueKind == JsonValueKind.String)
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.WriteLine("\n[THINKING]");
                Console.WriteLine(reasoning.GetString());
                Console.ResetColor();
            }
        }
#pragma warning disable CA1031
        catch
#pragma warning restore CA1031
        { /* ignore non-JSON responses */ }

        return response;
    }
}