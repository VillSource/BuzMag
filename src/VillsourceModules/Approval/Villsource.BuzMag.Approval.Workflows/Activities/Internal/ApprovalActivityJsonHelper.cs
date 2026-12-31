using System.Text.Json;
using System.Text.Json.Nodes;
using Elsa.Workflows;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Elsa.Core.Helpers;

namespace Villsource.BuzMag.Approval.Workflows.Activities.Internal;

internal static class ApprovalActivityJsonHelper
{
    public static ApprovalResumeStimulus? GetResumeStimulus(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.WorkflowExecutionContext.Input.TryGetValue(ApprovalWorkflowInputKeys.ResumeStimulus, out object? raw) &&
            raw is not null)
        {
            return WorkflowJsonHelper.Parse<ApprovalResumeStimulus>(raw);
        }

        return null;
    }

    public static JsonObject? TryParseJsonObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static JsonArray? TryParseJsonArray(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(json) as JsonArray;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
