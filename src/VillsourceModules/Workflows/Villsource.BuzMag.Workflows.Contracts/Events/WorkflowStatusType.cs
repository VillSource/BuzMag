using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// Built-in workflow statuses corresponding to <see cref="UserActionType"/> outcomes
/// (e.g., <see cref="UserActionType.Return"/> maps to <see cref="Returned"/>).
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

public static class WorkflowStatusTypeMapping
{
    public static WorkflowStatusType? FromUserAction(UserActionType action) =>
        action switch
        {
            UserActionType.Submit => WorkflowStatusType.Submitted,
            UserActionType.Approve => WorkflowStatusType.Approved,
            UserActionType.Reject => WorkflowStatusType.Rejected,
            UserActionType.Withdraw => WorkflowStatusType.Withdrawn,
            UserActionType.Return => WorkflowStatusType.Returned,
            _ => null
        };
}
