using System.Text.Json;

namespace Villsource.BuzMag.Approval.Domain;

internal static class ApprovalRules
{
    public const int MaxRefIdLength = 64;
    public const int MaxSourceLength = 64;
    public const int MaxDocTypeLength = 64;
    public const int MaxDocNoLength = 128;
    public const int MaxUrlLength = 512;
    public const int MaxTitleLength = 256;
    public const int MaxActorIdLength = 128;
    public const int MaxActorNameLength = 256;
    public const int MaxStatusLength = 64;
    public const int MaxStageNameLength = 128;
    public const int MaxActionLength = 128;
    public const int MaxCommentLength = 4000;
    public const int MaxWorkflowIdLength = 256;
    public const int MaxInstructionsLength = 2000;
    public const int MaxResolvedByRuleLength = 256;
    public const int MaxEnumLength = 64;

    public static string NormalizeRequired(string value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{paramName} is required.", paramName);
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{paramName} must not exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }

    public static string? NormalizeOptional(string? value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{paramName} must not exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }

    public static JsonDocument CloneJsonDocument(JsonDocument source, string paramName)
    {
        if (source is null)
        {
            throw new ArgumentNullException(paramName);
        }

        return JsonDocument.Parse(source.RootElement.GetRawText());
    }

    public static JsonDocument? CloneOptionalJsonDocument(JsonDocument? source) =>
        source is null ? null : JsonDocument.Parse(source.RootElement.GetRawText());

    public static JsonDocument CloneJsonArrayOrEmpty(JsonDocument? source)
    {
        if (source is null)
        {
            return JsonDocument.Parse("[]");
        }

        if (source.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Expected a JSON array value.", nameof(source));
        }

        return JsonDocument.Parse(source.RootElement.GetRawText());
    }
}
