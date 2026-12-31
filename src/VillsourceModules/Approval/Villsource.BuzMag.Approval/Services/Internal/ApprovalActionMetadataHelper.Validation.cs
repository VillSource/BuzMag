using System.Globalization;
using System.Net;
using System.Text.Json;
using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Services.Internal;

internal static partial class ApprovalActionMetadataHelper
{
    public static void ValidateSubmissionAgainstMetadata(
        ApprovalActionDefinitionDto actionDef,
        string? comment,
        string? actionInputJson)
    {
        ArgumentNullException.ThrowIfNull(actionDef);

        if (actionDef.Metadata.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        ValidateRequiredComment(actionDef, comment);

        if (!TryGetConfiguredFields(actionDef.Metadata, out JsonElement fieldsElement))
        {
            return;
        }

        using JsonDocument? inputDoc = ParseActionInputObject(actionInputJson, actionDef.Action);
        ValidateConfiguredFields(actionDef.Action, fieldsElement, inputDoc?.RootElement);
    }

    private static void ValidateRequiredComment(ApprovalActionDefinitionDto actionDef, string? comment)
    {
        if (TryGetPropertyCaseInsensitive(actionDef.Metadata, "requiresComment", out JsonElement requiresCommentEl) &&
            requiresCommentEl.ValueKind == JsonValueKind.True &&
            string.IsNullOrWhiteSpace(comment))
        {
            string message = $"A comment is required for action '{actionDef.Action}'.";
            throw new CustomException(message, [message], HttpStatusCode.UnprocessableEntity);
        }
    }

    private static bool TryGetConfiguredFields(JsonElement metadata, out JsonElement fieldsElement) =>
        TryGetPropertyCaseInsensitive(metadata, "fields", out fieldsElement) &&
        fieldsElement.ValueKind == JsonValueKind.Array &&
        fieldsElement.GetArrayLength() > 0;

    private static JsonDocument? ParseActionInputObject(string? actionInputJson, string actionName)
    {
        if (string.IsNullOrWhiteSpace(actionInputJson))
        {
            return null;
        }

        JsonDocument inputDoc;
        try
        {
            inputDoc = JsonDocument.Parse(actionInputJson);
        }
        catch (JsonException ex)
        {
            string message = $"Invalid JSON provided in action input for action '{actionName}'.";
            throw new CustomException(message, ex, [message], HttpStatusCode.BadRequest);
        }

        if (inputDoc.RootElement.ValueKind != JsonValueKind.Object)
        {
            inputDoc.Dispose();
            string message = $"Action input for action '{actionName}' must be a JSON object.";
            throw new CustomException(message, [message], HttpStatusCode.UnprocessableEntity);
        }

        return inputDoc;
    }

    private static void ValidateConfiguredFields(
        string actionName,
        JsonElement fieldsElement,
        JsonElement? inputRoot)
    {
        var errors = new List<string>();
        foreach (JsonElement field in fieldsElement.EnumerateArray())
        {
            ValidateSingleField(actionName, field, inputRoot, errors);
        }

        if (errors.Count > 0)
        {
            throw new CustomException(errors[0], errors, HttpStatusCode.UnprocessableEntity);
        }
    }

    private static void ValidateSingleField(
        string actionName,
        JsonElement field,
        JsonElement? inputRoot,
        List<string> errors)
    {
        if (field.ValueKind != JsonValueKind.Object || !TryReadNonEmptyStringProperty(field, "name", out string fieldName))
        {
            return;
        }

        if (!TryResolveFieldValue(inputRoot, fieldName, out JsonElement resolvedValue))
        {
            if (IsFieldRequired(field))
            {
                errors.Add($"Field '{fieldName}' is required for action '{actionName}'.");
            }

            return;
        }

        if (TryReadNonEmptyStringProperty(field, "type", out string fieldType))
        {
            ValidateFieldType(fieldName, fieldType, resolvedValue, errors);
        }
    }

    private static bool TryResolveFieldValue(JsonElement? inputRoot, string fieldName, out JsonElement value)
    {
        if (inputRoot.HasValue && TryGetPropertyCaseInsensitive(inputRoot.Value, fieldName, out value))
        {
            return !IsEmptyJsonValue(value);
        }

        value = default;
        return false;
    }

    private static bool IsFieldRequired(JsonElement field) =>
        TryGetPropertyCaseInsensitive(field, "required", out JsonElement reqEl) &&
        reqEl.ValueKind == JsonValueKind.True;

    private static bool IsEmptyJsonValue(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => true,
            JsonValueKind.String => string.IsNullOrWhiteSpace(value.GetString()),
            JsonValueKind.Array => value.GetArrayLength() == 0,
            _ => false,
        };

    private static void ValidateFieldType(
        string fieldName,
        string fieldType,
        JsonElement value,
        List<string> errors)
    {
        if (IsNumericFieldType(fieldType) && !IsValidNumberValue(value))
        {
            errors.Add($"Field '{fieldName}' must be a valid number.");
        }
        else if (IsBooleanFieldType(fieldType) && !IsValidBooleanValue(value))
        {
            errors.Add($"Field '{fieldName}' must be a valid boolean.");
        }
    }

    private static bool IsNumericFieldType(string fieldType) =>
        fieldType.ToUpperInvariant() is "NUMBER" or "DECIMAL" or "INTEGER" or "INT";

    private static bool IsBooleanFieldType(string fieldType) =>
        fieldType.ToUpperInvariant() is "BOOLEAN" or "BOOL";

    private static bool IsValidNumberValue(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number ||
        (value.ValueKind == JsonValueKind.String &&
         decimal.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out _));

    private static bool IsValidBooleanValue(JsonElement value) =>
        value.ValueKind is JsonValueKind.True or JsonValueKind.False ||
        (value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out _));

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
}
