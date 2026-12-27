using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Services;

public sealed record TaskActionTarget(Guid? TaskId, string BookmarkId, PendingUserActionDto Action);

public interface ITaskActions
{
    Task<TaskActionTarget[]> VisibleAsync(string instanceId, CancellationToken ct = default);
    Task RecordAsync(TriggerUserActionCommand command, Guid? taskId, Guid attempt, string eventName, string kind,
        string? reason, CancellationToken ct = default);
    Task<bool> ResumeAsync(TriggerUserActionCommand command, TaskActionTarget target, Guid attempt,
        string action, Dictionary<string, object> input, CancellationToken ct = default);
}
