using System.Text.Json;
using Elsa.Workflows.Helpers;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Entities;
using Elsa.Workflows.Runtime.Filters;
using Elsa.Workflows.Runtime.Stimuli;
using Mediator;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

/// <summary>
/// Lists active Elsa bookmarks waiting for a <see cref="UserActionEvent"/>.
/// </summary>
public sealed class ListUserActionsQueryHandler(IBookmarkStore bookmarkStore, ITaskActions tasks)
    : IQueryHandler<ListUserActionsQuery, IReadOnlyList<PendingUserActionDto>>
{
    private static readonly string UserActionTypeName = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();

    public async ValueTask<IReadOnlyList<PendingUserActionDto>> Handle(
        ListUserActionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filter = new BookmarkFilter
        {
            WorkflowInstanceId = query.InstanceId,
            Name = UserActionTypeName
        };

        var bookmarks = await bookmarkStore
            .FindManyAsync(filter, cancellationToken)
            .ConfigureAwait(false);

        var visible = await tasks.VisibleAsync(query.InstanceId, cancellationToken).ConfigureAwait(false);
        return bookmarks
            .Where(b => b.Metadata?.TryGetValue("taskId", out var key) != true ||
                (Guid.TryParse(key, out var id) && visible.Contains(id)))
            .OrderBy(b => b.CreatedAt)
            .ThenBy(b => b.Id, StringComparer.Ordinal)
            .Select(MapToDto)
            .DistinctBy(dto => dto.EventName, StringComparer.Ordinal)
            .ToList();
    }

    private static PendingUserActionDto MapToDto(StoredBookmark bookmark)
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
