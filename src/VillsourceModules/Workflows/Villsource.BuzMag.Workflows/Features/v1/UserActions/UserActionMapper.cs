using System.Text.Json;
using Elsa.Workflows.Runtime.Entities;
using Elsa.Workflows.Runtime.Stimuli;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

internal static class UserActionMapper
{
    internal static PendingUserActionDto MapToDto(StoredBookmark bookmark)
    {
        string? eventName = null;
        string? rawMetadata = null;

        if (bookmark.Metadata is not null)
        {
            bookmark.Metadata.TryGetValue("eventName", out eventName);
            bookmark.Metadata.TryGetValue("metadata", out rawMetadata);
        }

        if (string.IsNullOrWhiteSpace(eventName) && bookmark.Payload is EventStimulus stimulus)
        {
            eventName = stimulus.EventName;
        }

        string? action = !string.IsNullOrWhiteSpace(eventName)
            ? WorkflowActivityConstants.ExtractActionValueFromEventName(eventName)
            : null;

        return new PendingUserActionDto(
            EventName: eventName,
            Action: action,
            Metadata: ParseMetadata(rawMetadata));
    }

    private static Dictionary<string, object?>? ParseMetadata(string? rawMetadata)
    {
        if (string.IsNullOrWhiteSpace(rawMetadata))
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
