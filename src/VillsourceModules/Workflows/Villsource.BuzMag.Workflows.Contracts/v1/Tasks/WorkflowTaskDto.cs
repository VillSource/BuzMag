using System.ComponentModel;

namespace Villsource.BuzMag.Workflows.Contracts.v1.Tasks;

public sealed record WorkflowTaskDto(
    [property: Description("Stable document task ID, available before assignment and shared across parallel reviews.")]
    string TaskRefId,
    [property: Description("Workflow instance ID used by the UserActions endpoints.")]
    string InstanceId,
    string DefinitionId,
    int WorkflowVersion,
    [property: Description("Review step ID. Null until assigned. Use this for parallel inbox row keys.")]
    string? AssignmentRefId,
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
    [property: Description("Elsa execution state, independent of the business outcome.")]
    string ExecutionStatus,
    [property: Description("Pending, Completed, Superseded or Cancelled. Null until assigned.")]
    string? AssignmentStatus,
    [property: Description("Latest status set by the workflow definition. Null until the first update.")]
    string? BusinessStatus,
    int OpenReviewCount,
    [property: Description("The decision that completed this assignment, such as Approve or Reject.")]
    string? ActionTaken,
    Guid? CompletedByUserId,
    string? CancellationReason,
    DateTime CreatedAtUtc,
    [property: Description("Document end time in My Tasks, assignment close time in the inbox.")]
    DateTime? ClosedAtUtc);
