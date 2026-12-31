using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Services.Internal;

internal sealed record StoredApprovalAction(
    string Action,
    bool IsCustom,
    JsonElement Metadata,
    string? BookmarkId);

internal static class ApprovalActionMetadataHelper
{
    private static readonly string[] DefaultActions =
    [
        ApprovalBuiltInActions.Approve,
        ApprovalBuiltInActions.Reject,
        ApprovalBuiltInActions.Return,
    ];

    private static readonly HashSet<string> KnownMetadataPropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "label",
        "variant",
        "color",
        "icon",
        "order",
        "requiresComment",
        "confirm",
        "confirmMessage",
        "confirmTitle",
        "fields",
        "uiHints",
        "description",
    };

    public static JsonDocument BuildAllowedActionsJson(
        IReadOnlyList<string>? actions,
        string? customMetadataJson)
    {
        List<string> normalizedActions = NormalizeActionList(actions);
        JsonObject? customRoot = TryParseJsonObject(customMetadataJson);
        bool singleDirectMetadata = normalizedActions.Count == 1 && IsDirectMetadataObject(customRoot, normalizedActions[0]);

        var array = new JsonArray();
        foreach (string action in normalizedActions)
        {
            JsonObject metadata = CreateDefaultMetadata(action);
            JsonObject? overrideObj = ResolveOverrideObject(customRoot, action, singleDirectMetadata);
            if (overrideObj is not null)
            {
                MergeMetadata(metadata, overrideObj);
            }

            array.Add(CreateStoredEntryNode(action, !ApprovalBuiltInActions.IsBuiltIn(action), metadata, bookmarkId: null));
        }

        return JsonDocument.Parse(array.ToJsonString());
    }

    public static JsonDocument MergeActionTrigger(
        JsonDocument? existingAllowedActions,
        string action,
        string? actionMetadataJson,
        string bookmarkId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(bookmarkId);

        string normalizedAction = ApprovalBuiltInActions.NormalizeActionKey(action);
        string normalizedBookmarkId = bookmarkId.Trim();

        List<StoredApprovalAction> existing = ParseStoredActions(existingAllowedActions);
        JsonObject? customRoot = TryParseJsonObject(actionMetadataJson);
        bool singleDirectMetadata = IsDirectMetadataObject(customRoot, normalizedAction);
        JsonObject? overrideObj = ResolveOverrideObject(customRoot, normalizedAction, singleDirectMetadata);

        var array = new JsonArray();
        bool updated = false;

        foreach (StoredApprovalAction entry in existing)
        {
            if (string.Equals(entry.Action, normalizedAction, StringComparison.OrdinalIgnoreCase))
            {
                JsonObject mergedMetadata = JsonNode.Parse(entry.Metadata.GetRawText()) as JsonObject
                    ?? CreateDefaultMetadata(normalizedAction);

                if (overrideObj is not null)
                {
                    MergeMetadata(mergedMetadata, overrideObj);
                }

                array.Add(CreateStoredEntryNode(
                    entry.Action,
                    entry.IsCustom,
                    mergedMetadata,
                    normalizedBookmarkId));
                updated = true;
            }
            else
            {
                JsonObject existingMetadata = JsonNode.Parse(entry.Metadata.GetRawText()) as JsonObject
                    ?? CreateDefaultMetadata(entry.Action);

                array.Add(CreateStoredEntryNode(
                    entry.Action,
                    entry.IsCustom,
                    existingMetadata,
                    entry.BookmarkId));
            }
        }

        if (!updated)
        {
            JsonObject metadata = CreateDefaultMetadata(normalizedAction);
            if (overrideObj is not null)
            {
                MergeMetadata(metadata, overrideObj);
            }

            array.Add(CreateStoredEntryNode(
                normalizedAction,
                !ApprovalBuiltInActions.IsBuiltIn(normalizedAction),
                metadata,
                normalizedBookmarkId));
        }

        return JsonDocument.Parse(array.ToJsonString());
    }

    public static IReadOnlyList<ApprovalActionDefinitionDto> ParseAllowedActions(JsonDocument? allowedActions)
    {
        List<StoredApprovalAction> stored = ParseStoredActions(allowedActions);
        return stored
            .Select((entry, index) => (Entry: entry, Order: GetMetadataOrder(entry.Metadata), Index: index))
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Index)
            .Select(x => new ApprovalActionDefinitionDto(x.Entry.Action, x.Entry.IsCustom, x.Entry.Metadata))
            .ToList();
    }

    public static StoredApprovalAction? TryFindStoredAction(JsonDocument? allowedActions, string action)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return null;
        }

        string target = action.Trim();
        return ParseStoredActions(allowedActions)
            .FirstOrDefault(entry => string.Equals(entry.Action, target, StringComparison.OrdinalIgnoreCase));
    }

    public static string? TryGetActionBookmarkId(JsonDocument? allowedActions, string action) =>
        TryFindStoredAction(allowedActions, action)?.BookmarkId;

    public static JsonDocument BuildStringArrayJson(IReadOnlyList<string>? values)
    {
        var array = new JsonArray();
        if (values is not null)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string value in values)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                string trimmed = value.Trim();
                if (seen.Add(trimmed))
                {
                    array.Add(trimmed);
                }
            }
        }

        return JsonDocument.Parse(array.ToJsonString());
    }

    public static HashSet<string> ParseStringSet(JsonDocument? jsonArray)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (jsonArray is null || jsonArray.RootElement.ValueKind != JsonValueKind.Array)
        {
            return set;
        }

        foreach (JsonElement item in jsonArray.RootElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                string? value = item.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    set.Add(value.Trim());
                }
            }
        }

        return set;
    }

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

        if (TryGetPropertyCaseInsensitive(actionDef.Metadata, "requiresComment", out JsonElement requiresCommentEl) &&
            requiresCommentEl.ValueKind == JsonValueKind.True &&
            string.IsNullOrWhiteSpace(comment))
        {
            string message = $"A comment is required for action '{actionDef.Action}'.";
            throw new CustomException(message, [message], HttpStatusCode.UnprocessableEntity);
        }

        if (!TryGetPropertyCaseInsensitive(actionDef.Metadata, "fields", out JsonElement fieldsEl) ||
            fieldsEl.ValueKind != JsonValueKind.Array ||
            fieldsEl.GetArrayLength() == 0)
        {
            return;
        }

        JsonDocument? inputDoc = null;
        if (!string.IsNullOrWhiteSpace(actionInputJson))
        {
            try
            {
                inputDoc = JsonDocument.Parse(actionInputJson);
            }
            catch (JsonException ex)
            {
                string message = $"Invalid JSON provided in action input for action '{actionDef.Action}'.";
                throw new CustomException(message, ex, [message], HttpStatusCode.BadRequest);
            }

            if (inputDoc.RootElement.ValueKind != JsonValueKind.Object)
            {
                inputDoc.Dispose();
                string message = $"Action input for action '{actionDef.Action}' must be a JSON object.";
                throw new CustomException(message, [message], HttpStatusCode.UnprocessableEntity);
            }
        }

        try
        {
            var errors = new List<string>();
            foreach (JsonElement field in fieldsEl.EnumerateArray())
            {
                if (field.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (!TryGetPropertyCaseInsensitive(field, "name", out JsonElement nameEl) ||
                    nameEl.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(nameEl.GetString()))
                {
                    continue;
                }

                string fieldName = nameEl.GetString()!.Trim();
                bool isRequired = TryGetPropertyCaseInsensitive(field, "required", out JsonElement reqEl) &&
                    reqEl.ValueKind == JsonValueKind.True;
                string? fieldType = TryGetPropertyCaseInsensitive(field, "type", out JsonElement typeEl) &&
                    typeEl.ValueKind == JsonValueKind.String
                    ? typeEl.GetString()?.Trim()
                    : null;

                JsonElement resolvedValue = default;
                bool hasValue = inputDoc is not null &&
                    TryGetPropertyCaseInsensitive(inputDoc.RootElement, fieldName, out resolvedValue);

                bool isEmpty = !hasValue || IsEmptyJsonValue(resolvedValue);
                if (isRequired && isEmpty)
                {
                    errors.Add($"Field '{fieldName}' is required for action '{actionDef.Action}'.");
                    continue;
                }

                if (!isEmpty && !string.IsNullOrWhiteSpace(fieldType))
                {
                    ValidateFieldType(fieldName, fieldType, resolvedValue, errors);
                }
            }

            if (errors.Count > 0)
            {
                throw new CustomException(errors[0], errors, HttpStatusCode.UnprocessableEntity);
            }
        }
        finally
        {
            inputDoc?.Dispose();
        }
    }

    private static List<StoredApprovalAction> ParseStoredActions(JsonDocument? allowedActions)
    {
        var result = new List<StoredApprovalAction>();
        if (allowedActions is null || allowedActions.RootElement.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (JsonElement item in allowedActions.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (!TryGetPropertyCaseInsensitive(item, "action", out JsonElement actionEl) ||
                actionEl.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(actionEl.GetString()))
            {
                continue;
            }

            string action = actionEl.GetString()!.Trim();
            bool isCustom = TryGetPropertyCaseInsensitive(item, "isCustom", out JsonElement isCustomEl) &&
                isCustomEl.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? isCustomEl.GetBoolean()
                : !ApprovalBuiltInActions.IsBuiltIn(action);

            JsonElement metadata = TryGetPropertyCaseInsensitive(item, "metadata", out JsonElement metadataEl) &&
                metadataEl.ValueKind == JsonValueKind.Object
                ? metadataEl.Clone()
                : JsonElement.Parse(CreateDefaultMetadata(action).ToJsonString());

            string? bookmarkId = TryGetPropertyCaseInsensitive(item, "bookmarkId", out JsonElement bmEl) &&
                bmEl.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(bmEl.GetString())
                ? bmEl.GetString()!.Trim()
                : null;

            result.Add(new StoredApprovalAction(action, isCustom, metadata, bookmarkId));
        }

        return result;
    }

    private static List<string> NormalizeActionList(IReadOnlyList<string>? actions)
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (actions is not null)
        {
            foreach (string raw in actions)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string normalized = ApprovalBuiltInActions.NormalizeActionKey(raw);
                if (seen.Add(normalized))
                {
                    list.Add(normalized);
                }
            }
        }

        if (list.Count == 0)
        {
            list.AddRange(DefaultActions);
        }

        return list;
    }

    private static JsonObject CreateDefaultMetadata(string action)
    {
        if (string.Equals(action, ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase))
        {
            return new JsonObject
            {
                ["label"] = "Approve",
                ["variant"] = "primary",
                ["icon"] = "check",
                ["order"] = 10,
                ["requiresComment"] = false,
                ["fields"] = new JsonArray(),
            };
        }

        if (string.Equals(action, ApprovalBuiltInActions.Acknowledge, StringComparison.OrdinalIgnoreCase))
        {
            return new JsonObject
            {
                ["label"] = "Acknowledge",
                ["variant"] = "secondary",
                ["icon"] = "check-circle",
                ["order"] = 15,
                ["requiresComment"] = false,
                ["fields"] = new JsonArray(),
            };
        }

        if (string.Equals(action, ApprovalBuiltInActions.Return, StringComparison.OrdinalIgnoreCase))
        {
            return new JsonObject
            {
                ["label"] = "Return",
                ["variant"] = "warning",
                ["icon"] = "corner-up-left",
                ["order"] = 20,
                ["requiresComment"] = true,
                ["fields"] = new JsonArray(),
            };
        }

        if (string.Equals(action, ApprovalBuiltInActions.Reject, StringComparison.OrdinalIgnoreCase))
        {
            return new JsonObject
            {
                ["label"] = "Reject",
                ["variant"] = "destructive",
                ["icon"] = "x",
                ["order"] = 30,
                ["requiresComment"] = true,
                ["fields"] = new JsonArray(),
            };
        }

        if (string.Equals(action, ApprovalBuiltInActions.Withdraw, StringComparison.OrdinalIgnoreCase))
        {
            return new JsonObject
            {
                ["label"] = "Withdraw",
                ["variant"] = "outline",
                ["icon"] = "undo",
                ["order"] = 40,
                ["requiresComment"] = false,
                ["fields"] = new JsonArray(),
            };
        }

        return new JsonObject
        {
            ["label"] = HumanizeActionName(action),
            ["variant"] = "outline",
            ["order"] = 50,
            ["requiresComment"] = false,
            ["fields"] = new JsonArray(),
        };
    }

    private static JsonObject CreateStoredEntryNode(
        string action,
        bool isCustom,
        JsonObject metadata,
        string? bookmarkId)
    {
        var node = new JsonObject
        {
            ["action"] = action,
            ["isCustom"] = isCustom,
            ["metadata"] = metadata,
        };

        if (!string.IsNullOrWhiteSpace(bookmarkId))
        {
            node["bookmarkId"] = bookmarkId;
        }

        return node;
    }

    private static JsonObject? TryParseJsonObject(string? json)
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

    private static bool IsDirectMetadataObject(JsonObject? root, string singleActionName)
    {
        if (root is null || root.Count == 0)
        {
            return false;
        }

        if (root.Any(kvp => string.Equals(kvp.Key, singleActionName, StringComparison.OrdinalIgnoreCase) && kvp.Value is JsonObject))
        {
            return false;
        }

        return root.Any(kvp => KnownMetadataPropertyNames.Contains(kvp.Key));
    }

    private static JsonObject? ResolveOverrideObject(JsonObject? root, string actionName, bool singleDirectMetadata)
    {
        if (root is null)
        {
            return null;
        }

        foreach (KeyValuePair<string, JsonNode?> kvp in root)
        {
            if (string.Equals(kvp.Key, actionName, StringComparison.OrdinalIgnoreCase) && kvp.Value is JsonObject nested)
            {
                return nested;
            }
        }

        return singleDirectMetadata ? root : null;
    }

    private static void MergeMetadata(JsonObject target, JsonObject source)
    {
        foreach (KeyValuePair<string, JsonNode?> kvp in source)
        {
            string? existingKey = target
                .Where(targetKvp => string.Equals(targetKvp.Key, kvp.Key, StringComparison.OrdinalIgnoreCase))
                .Select(targetKvp => targetKvp.Key)
                .FirstOrDefault();

            string keyToWrite = existingKey ?? kvp.Key;
            target[keyToWrite] = kvp.Value?.DeepClone();
        }
    }

    private static int GetMetadataOrder(JsonElement metadata)
    {
        if (metadata.ValueKind == JsonValueKind.Object &&
            TryGetPropertyCaseInsensitive(metadata, "order", out JsonElement orderEl) &&
            orderEl.ValueKind == JsonValueKind.Number &&
            orderEl.TryGetInt32(out int order))
        {
            return order;
        }

        return 50;
    }

    private static bool IsEmptyJsonValue(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => true,
            JsonValueKind.String => string.IsNullOrWhiteSpace(value.GetString()),
            JsonValueKind.Array => value.GetArrayLength() == 0,
            _ => false,
        };
    }

    private static void ValidateFieldType(
        string fieldName,
        string fieldType,
        JsonElement value,
        List<string> errors)
    {
        if (string.Equals(fieldType, "number", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fieldType, "decimal", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fieldType, "integer", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fieldType, "int", StringComparison.OrdinalIgnoreCase))
        {
            bool validNumber = value.ValueKind == JsonValueKind.Number ||
                (value.ValueKind == JsonValueKind.String &&
                 decimal.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out _));

            if (!validNumber)
            {
                errors.Add($"Field '{fieldName}' must be a valid number.");
            }
        }
        else if (string.Equals(fieldType, "boolean", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(fieldType, "bool", StringComparison.OrdinalIgnoreCase))
        {
            bool validBool = value.ValueKind is JsonValueKind.True or JsonValueKind.False ||
                (value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out _));

            if (!validBool)
            {
                errors.Add($"Field '{fieldName}' must be a valid boolean.");
            }
        }
    }

    private static string HumanizeActionName(string action)
    {
        string cleaned = action.Replace('_', ' ').Replace('-', ' ').Trim();
        if (cleaned.Length == 0)
        {
            return action;
        }

        var sb = new StringBuilder(cleaned.Length + 8);
        for (int i = 0; i < cleaned.Length; i++)
        {
            char c = cleaned[i];
            if (i > 0 && char.IsUpper(c) && cleaned[i - 1] != ' ' && !char.IsUpper(cleaned[i - 1]))
            {
                sb.Append(' ');
            }

            if (i == 0 || cleaned[i - 1] == ' ')
            {
                sb.Append(char.ToUpper(c, CultureInfo.InvariantCulture));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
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
}
