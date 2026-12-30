namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// Built-in workflow statuses corresponding to <see cref="v1.UserActions.UserActionType"/> outcomes
/// (e.g., <see cref="v1.UserActions.UserActionType.Return"/> maps to <see cref="Returned"/>).
/// </summary>
public enum WorkflowStatusType
{
    Submitted = 0,
    Approved = 1,
    Rejected = 2,
    Withdrawn = 3,
    Returned = 4,
    Cancelled = 5,
}
