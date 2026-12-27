using System.ComponentModel;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Result returned after dispatching a user action event to Elsa.
/// </summary>
public sealed record TriggerUserActionResponse(
    string EventName,
    string InstanceId,
    string Action,
    [property: Description("True when Elsa accepted this action. This does not indicate that the whole workflow has finished.")]
    bool Dispatched);
