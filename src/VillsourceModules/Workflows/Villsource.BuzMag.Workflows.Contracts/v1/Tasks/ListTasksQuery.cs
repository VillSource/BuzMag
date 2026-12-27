using System.ComponentModel;
using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.Tasks;

public sealed record ListTasksQuery(bool AwaitingAction, string? Status = null)
    : IQuery<PagedResponse<WorkflowTaskDto>>, IPagedQuery
{
    public static IReadOnlyList<string> AllowedStatuses { get; } = ["Pending", "Completed", "Cancelled"];

    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
}

public sealed record WorkflowTaskDto(
    [property: Description("Stable document task ID, available before assignment and shared across parallel reviews.")]
    Guid TaskId,
    [property: Description("Workflow instance ID used by the UserActions endpoints.")]
    string InstanceId,
    string DefinitionId,
    int WorkflowVersion,
    [property: Description("Review step ID. Null until assigned. Use this for parallel inbox row keys.")]
    Guid? AssignmentId,
    string? ActivityExecutionId,
    string CorrelationId,
    string SourceName,
    string ObjectType,
    string DocumentId,
    string? DocumentNumber,
    string Title,
    [property: Description("Application-relative link to the source document.")]
    string? SourceUrl,
    [property: Description("JSON-encoded string of selected document fields captured at assignment time.")]
    string? DocumentSnapshot,
    Guid OwnerUserId,
    Guid InitiatorUserId,
    [property: Description("Null while the submitted document has no reviewer.")]
    Guid? AssigneeUserId,
    string? Message,
    [property: Description("Pending, Completed or Cancelled. Both approval and rejection complete a task.")]
    string Status,
    [property: Description("Latest document status sent by Update Object Status, for example Approved or Rejected. Null before the first update. Forced cancellation sets Cancelled.")]
    string? WorkflowStatus,
    [property: Description("The decision that completed this assignment, such as Approve or Reject.")]
    string? ActionTaken,
    Guid? CompletedByUserId,
    string? CancellationReason,
    DateTime CreatedAtUtc,
    [property: Description("UTC time of completion or cancellation. Null while pending.")]
    DateTime? ClosedAtUtc);
