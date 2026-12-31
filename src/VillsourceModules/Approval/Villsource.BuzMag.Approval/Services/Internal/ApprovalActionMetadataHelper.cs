using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Services.Internal;

internal sealed record StoredApprovalAction(
    string Action,
    bool IsCustom,
    JsonElement Metadata,
    string? BookmarkId);

internal static partial class ApprovalActionMetadataHelper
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

    private static List<StoredApprovalAction> ParseStoredActions(JsonDocument? allowedActions)
    {
        var result = new List<StoredApprovalAction>();
        if (allowedActions is null || allowedActions.RootElement.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (JsonElement item in allowedActions.RootElement.EnumerateArray())
        {
            StoredApprovalAction? parsed = TryParseStoredActionElement(item);
            if (parsed is not null)
            {
                result.Add(parsed);
            }
        }

        return result;
    }

    private static StoredApprovalAction? TryParseStoredActionElement(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object || !TryReadNonEmptyStringProperty(item, "action", out string action))
        {
            return null;
        }

        bool isCustom = TryReadBooleanProperty(item, "isCustom", out bool parsedIsCustom)
            ? parsedIsCustom
            : !ApprovalBuiltInActions.IsBuiltIn(action);

        JsonElement metadata = TryGetPropertyCaseInsensitive(item, "metadata", out JsonElement metadataEl) &&
            metadataEl.ValueKind == JsonValueKind.Object
            ? metadataEl.Clone()
            : JsonElement.Parse(CreateDefaultMetadata(action).ToJsonString());

        string? bookmarkId = TryReadNonEmptyStringProperty(item, "bookmarkId", out string parsedBookmarkId)
            ? parsedBookmarkId
            : null;

        return new StoredApprovalAction(action, isCustom, metadata, bookmarkId);
    }

    private static bool TryReadNonEmptyStringProperty(JsonElement obj, string propertyName, out string value)
    {
        if (TryGetPropertyCaseInsensitive(obj, propertyName, out JsonElement element) &&
            element.ValueKind == JsonValueKind.String)
        {
            string? raw = element.GetString();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                value = raw.Trim();
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static bool TryReadBooleanProperty(JsonElement obj, string propertyName, out bool value)
    {
        if (TryGetPropertyCaseInsensitive(obj, propertyName, out JsonElement element) &&
            element.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = element.GetBoolean();
            return true;
        }

        value = false;
        return false;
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

    private static JsonObject CreateDefaultMetadata(string action) =>
        action.ToUpperInvariant() switch
        {
            "APPROVE" => BuildMetadataObject("Approve", "primary", "check", 10, requiresComment: false),
            "ACKNOWLEDGE" => BuildMetadataObject("Acknowledge", "secondary", "check-circle", 15, requiresComment: false),
            "RETURN" => BuildMetadataObject("Return", "warning", "corner-up-left", 20, requiresComment: true),
            "REJECT" => BuildMetadataObject("Reject", "destructive", "x", 30, requiresComment: true),
            "WITHDRAW" => BuildMetadataObject("Withdraw", "outline", "undo", 40, requiresComment: false),
            _ => BuildMetadataObject(HumanizeActionName(action), "outline", icon: null, 50, requiresComment: false),
        };

    private static JsonObject BuildMetadataObject(
        string label,
        string variant,
        string? icon,
        int order,
        bool requiresComment)
    {
        var metadata = new JsonObject
        {
            ["label"] = label,
            ["variant"] = variant,
        };

        if (icon is not null)
        {
            metadata["icon"] = icon;
        }

        metadata["order"] = order;
        metadata["requiresComment"] = requiresComment;
        metadata["fields"] = new JsonArray();

        return metadata;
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
}
