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
}
