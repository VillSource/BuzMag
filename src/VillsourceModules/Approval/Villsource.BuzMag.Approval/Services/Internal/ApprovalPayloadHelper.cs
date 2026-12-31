using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Services.Internal;

internal static class ApprovalPayloadHelper
{
    public static JsonDocument CloneDocument(JsonDocument source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return JsonDocument.Parse(source.RootElement.GetRawText());
    }

    public static object? ToElsaCompatibleObject(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => ConvertObject(element),
            JsonValueKind.Array => ConvertArray(element),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => ConvertNumber(element),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => element.GetRawText(),
        };
    }

    public static (bool Found, object? Value) TryExtractByPath(
        JsonElement root,
        string path,
        PayloadValueType targetType,
        object? defaultValue = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return (false, defaultValue);
        }

        string normalizedPath = NormalizePath(path);
        if (string.IsNullOrWhiteSpace(normalizedPath))
        {
            return ConvertValue(root, targetType, defaultValue);
        }

        List<PathToken> tokens = TokenizePath(normalizedPath);
        if (tokens.Count == 0)
        {
            return (false, defaultValue);
        }

        JsonElement current = root;
        foreach (PathToken token in tokens)
        {
            if (!TryStepToken(current, token, out current))
            {
                return (false, defaultValue);
            }
        }

        return ConvertValue(current, targetType, defaultValue);
    }

    private static string NormalizePath(string path)
    {
        string normalized = path.Trim();
        if (normalized.StartsWith("$.", StringComparison.Ordinal))
        {
            return normalized[2..];
        }

        return normalized.StartsWith('$') ? normalized[1..] : normalized;
    }

    private static bool TryStepToken(JsonElement current, PathToken token, out JsonElement next)
    {
        if (token.IsIndex)
        {
            if (current.ValueKind == JsonValueKind.Array && token.Index >= 0 && token.Index < current.GetArrayLength())
            {
                next = current[token.Index];
                return true;
            }

            next = default;
            return false;
        }

        if (current.ValueKind == JsonValueKind.Object)
        {
            return TryGetPropertyCaseInsensitive(current, token.PropertyName!, out next);
        }

        next = default;
        return false;
    }

    private static Dictionary<string, object?> ConvertObject(JsonElement element)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            dict[property.Name] = ToElsaCompatibleObject(property.Value);
        }

        return dict;
    }

    private static List<object?> ConvertArray(JsonElement element)
    {
        var list = new List<object?>(element.GetArrayLength());
        foreach (JsonElement item in element.EnumerateArray())
        {
            list.Add(ToElsaCompatibleObject(item));
        }

        return list;
    }

    private static object ConvertNumber(JsonElement element)
    {
        if (element.TryGetInt64(out long longValue))
        {
            return longValue;
        }

        if (element.TryGetDecimal(out decimal decimalValue))
        {
            return decimalValue;
        }

        return element.GetDouble();
    }

    private static (bool Found, object? Value) ConvertValue(
        JsonElement element,
        PayloadValueType targetType,
        object? defaultValue)
    {
        if (IsNullOrUndefined(element))
        {
            return (true, defaultValue);
        }

        return targetType switch
        {
            PayloadValueType.String => ConvertString(element),
            PayloadValueType.Decimal => ConvertDecimal(element, defaultValue),
            PayloadValueType.Int => ConvertInt(element, defaultValue),
            PayloadValueType.Bool => ConvertBool(element, defaultValue),
            PayloadValueType.Date => ConvertDate(element, defaultValue),
            PayloadValueType.Json => ConvertJson(element),
            _ => (false, defaultValue),
        };
    }

    private static bool IsNullOrUndefined(JsonElement element) =>
        element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined;

    private static (bool Found, object? Value) ConvertString(JsonElement element) =>
        (true, element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText());

    private static (bool Found, object? Value) ConvertJson(JsonElement element) =>
        (true, JsonNode.Parse(element.GetRawText()));

    private static (bool Found, object? Value) ConvertDecimal(JsonElement element, object? defaultValue)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out decimal numericValue))
        {
            return (true, numericValue);
        }

        if (element.ValueKind == JsonValueKind.String &&
            decimal.TryParse(element.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsedValue))
        {
            return (true, parsedValue);
        }

        return (false, defaultValue);
    }

    private static (bool Found, object? Value) ConvertInt(JsonElement element, object? defaultValue)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            if (element.TryGetInt32(out int intValue))
            {
                return (true, intValue);
            }

            if (element.TryGetDecimal(out decimal decValue) &&
                decimal.Truncate(decValue) == decValue &&
                decValue >= int.MinValue &&
                decValue <= int.MaxValue)
            {
                return (true, (int)decValue);
            }
        }

        if (element.ValueKind == JsonValueKind.String &&
            int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedValue))
        {
            return (true, parsedValue);
        }

        return (false, defaultValue);
    }

    private static (bool Found, object? Value) ConvertBool(JsonElement element, object? defaultValue)
    {
        if (element.ValueKind == JsonValueKind.True)
        {
            return (true, true);
        }

        if (element.ValueKind == JsonValueKind.False)
        {
            return (true, false);
        }

        if (element.ValueKind == JsonValueKind.String &&
            bool.TryParse(element.GetString(), out bool parsedBool))
        {
            return (true, parsedBool);
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int numericBool))
        {
            return (true, numericBool != 0);
        }

        return (false, defaultValue);
    }

    private static (bool Found, object? Value) ConvertDate(JsonElement element, object? defaultValue)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            return (false, defaultValue);
        }

        string? raw = element.GetString();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return (false, defaultValue);
        }

        if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset dto))
        {
            return (true, dto);
        }

        if (DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly dateOnly))
        {
            return (true, new DateTimeOffset(dateOnly.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));
        }

        return (false, defaultValue);
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value))
        {
            return true;
        }

        JsonProperty? match = obj.EnumerateObject()
            .Cast<JsonProperty?>()
            .FirstOrDefault(p => string.Equals(p!.Value.Name, name, StringComparison.OrdinalIgnoreCase));

        if (match.HasValue)
        {
            value = match.Value.Value;
            return true;
        }

        value = default;
        return false;
    }

    private static List<PathToken> TokenizePath(string path)
    {
        var tokens = new List<PathToken>();
        int i = 0;

        while (i < path.Length)
        {
            if (path[i] == '.')
            {
                i++;
                continue;
            }

            if (path[i] == '[')
            {
                if (!TryReadArrayIndexToken(path, i, out PathToken indexToken, out i))
                {
                    return [];
                }

                tokens.Add(indexToken);
                continue;
            }

            i = ReadPropertySegment(path, i, tokens);
        }

        return tokens;
    }

    private static bool TryReadArrayIndexToken(string path, int openBracketIndex, out PathToken token, out int nextIndex)
    {
        int close = path.IndexOf(']', openBracketIndex + 1);
        if (close < 0)
        {
            token = default;
            nextIndex = openBracketIndex;
            return false;
        }

        string indexText = path[(openBracketIndex + 1)..close].Trim();
        if (!int.TryParse(indexText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index))
        {
            token = default;
            nextIndex = openBracketIndex;
            return false;
        }

        token = PathToken.ForIndex(index);
        nextIndex = close + 1;
        return true;
    }

    private static int ReadPropertySegment(string path, int startIndex, List<PathToken> tokens)
    {
        int i = startIndex;
        while (i < path.Length && path[i] != '.' && path[i] != '[')
        {
            i++;
        }

        string propName = path[startIndex..i].Trim();
        if (propName.Length > 0)
        {
            tokens.Add(PathToken.ForProperty(propName));
        }

        return i;
    }

    private readonly record struct PathToken(bool IsIndex, int Index, string? PropertyName)
    {
        public static PathToken ForIndex(int index) => new(true, index, null);
        public static PathToken ForProperty(string name) => new(false, -1, name);
    }
}
