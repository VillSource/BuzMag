using System.Text.Json.Nodes;
using FSH.Framework.Shared.Persistence;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Endpoints;

/// <summary>Describe the JSON emitted by workflow lists without changing other modules' paging schemas.</summary>
public sealed class WorkflowTaskSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);
        if (schema.Properties is not { } properties)
        {
            return Task.CompletedTask;
        }

        if (context.JsonTypeInfo.Type == typeof(PagedResponse<WorkflowTaskDto>))
        {
            // PagedResponse always serializes its items, totals and navigation flags.
            schema.Required = new HashSet<string>(properties.Keys, StringComparer.Ordinal);
            foreach (var property in properties.Values.OfType<OpenApiSchema>())
                SpecifyInteger(property);
        }
        else if (context.JsonTypeInfo.Type == typeof(WorkflowTaskDto))
        {
            if (properties.TryGetValue("workflowVersion", out var value) && value is OpenApiSchema version) SpecifyInteger(version);
            if (properties.TryGetValue("executionStatus", out var state) && state is OpenApiSchema status) SpecifyStatus(status);
        }
        return Task.CompletedTask;
    }

    internal static void SpecifyInteger(OpenApiSchema schema)
    {
        // The web JSON defaults also allow reading quoted numbers. Responses use JSON numbers.
        if (schema.Format is not ("int32" or "int64"))
        {
            return;
        }
        schema.Type = JsonSchemaType.Integer;
        schema.Pattern = null;
    }

    internal static void SpecifyStatus(OpenApiSchema schema) =>
        schema.Enum = ListTasksQuery.AllowedStatuses.Select(s => (JsonNode)JsonValue.Create(s)!).ToList();
}
