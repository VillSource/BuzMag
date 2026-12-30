using System.Text.Json;
using Elsa.Workflows.Runtime.Entities;
using Elsa.Workflows.Runtime.Stimuli;
using Riok.Mapperly.Abstractions;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class UserActionMapper
{
    [MapPropertyFromSource(nameof(PendingUserActionDto.EventName), Use = nameof(ResolveEventName))]
    [MapPropertyFromSource(nameof(PendingUserActionDto.ActionName), Use = nameof(ResolveActionName))]
    [MapPropertyFromSource(nameof(PendingUserActionDto.Context), Use = nameof(ParseContext))]
    internal static partial PendingUserActionDto ToPendingUserActionDto(this StoredBookmark bookmark);

    private static string? ResolveEventName(StoredBookmark bookmark)
    {
        if (bookmark.Metadata is not null &&
            bookmark.Metadata.TryGetValue("eventName", out string? eventName) &&
            !string.IsNullOrWhiteSpace(eventName))
        {
            return eventName;
        }

        return bookmark.Payload is EventStimulus stimulus && !string.IsNullOrWhiteSpace(stimulus.EventName)
            ? stimulus.EventName
            : null;
    }

    private static string? ResolveActionName(StoredBookmark bookmark)
    {
        string? eventName = ResolveEventName(bookmark);
        return !string.IsNullOrWhiteSpace(eventName)
            ? WorkflowActivityConstants.ResolveUserActionTarget(eventName).ActionName
            : null;
    }

    private static Dictionary<string, object?>? ParseContext(StoredBookmark bookmark)
    {
        if (bookmark.Metadata is null ||
            !bookmark.Metadata.TryGetValue("metadata", out string? rawMetadata) ||
            string.IsNullOrWhiteSpace(rawMetadata))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, object?>>(rawMetadata, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
