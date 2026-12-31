using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

internal static class DomainJson
{
    public static JsonDocument CloneRequired(
        JsonDocument source,
        [CallerArgumentExpression(nameof(source))] string paramName = "")
    {
        if (source is null)
        {
            throw new ArgumentNullException(paramName);
        }

        return JsonDocument.Parse(source.RootElement.GetRawText());
    }

    public static JsonDocument? CloneOptional(JsonDocument? source) =>
        source is null ? null : JsonDocument.Parse(source.RootElement.GetRawText());

    public static JsonDocument CloneArrayOrEmpty(
        JsonDocument? source,
        [CallerArgumentExpression(nameof(source))] string paramName = "")
    {
        if (source is null)
        {
            return JsonDocument.Parse("[]");
        }

        if (source.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Expected a JSON array value.", paramName);
        }

        return JsonDocument.Parse(source.RootElement.GetRawText());
    }

    public static HashSet<string> ParseStringSet(JsonDocument? source)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (source is null || source.RootElement.ValueKind != JsonValueKind.Array)
        {
            return set;
        }

        foreach (JsonElement item in source.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            string? value = item.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                set.Add(value.Trim());
            }
        }

        return set;
    }
}
