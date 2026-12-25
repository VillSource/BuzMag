using System.Text.Json.Serialization;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Supported user action types for Elsa <c>UserActionEvent</c> activities.
/// </summary>
[JsonConverter(typeof(UserActionTypeJsonConverter))]
public enum UserActionType
{
    Submit = 0,
    Approve = 1,
    Reject = 2,
    Withdrawn = 3,
    Return = 4,
    Custom = 5,
}
