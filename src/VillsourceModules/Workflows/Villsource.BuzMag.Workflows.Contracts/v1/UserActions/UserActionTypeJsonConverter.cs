using System.Text.Json;
using System.Text.Json.Serialization;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Deserializes <see cref="UserActionType"/> from enum names (e.g. <c>"Approve"</c>),
/// numeric values (e.g. <c>1</c>), or prefixed Elsa event names (e.g. <c>"user-action:approve"</c>).
/// Serializes as the enum name string.
/// </summary>
public sealed class UserActionTypeJsonConverter : JsonConverter<UserActionType>
{
    public const string EventNamePrefix = "user-action:";

    public override UserActionType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int numericValue))
        {
            var fromNumber = (UserActionType)numericValue;
            if (Enum.IsDefined(fromNumber))
            {
                return fromNumber;
            }

            throw new JsonException($"Invalid {nameof(UserActionType)} numeric value '{numericValue}'.");
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            string? raw = reader.GetString();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string trimmed = raw.Trim();
                string normalized = trimmed.StartsWith(EventNamePrefix, StringComparison.OrdinalIgnoreCase)
                    ? trimmed[EventNamePrefix.Length..].Trim()
                    : trimmed;

                if (Enum.TryParse<UserActionType>(normalized, ignoreCase: true, out var parsed) &&
                    Enum.IsDefined(parsed))
                {
                    return parsed;
                }
            }

            throw new JsonException(
                $"Invalid {nameof(UserActionType)} value '{raw}'. Expected one of: {string.Join(", ", Enum.GetNames<UserActionType>())} (optionally prefixed with '{EventNamePrefix}').");
        }

        throw new JsonException($"Unexpected token {reader.TokenType} when parsing {nameof(UserActionType)}.");
    }

    public override void Write(Utf8JsonWriter writer, UserActionType value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.ToString());
    }
}
