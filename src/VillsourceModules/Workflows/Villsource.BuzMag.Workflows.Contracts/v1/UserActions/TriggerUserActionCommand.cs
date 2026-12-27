using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

/// <summary>
/// Command dispatched to publish a user action payload to the target Elsa user action event.
/// </summary>
public sealed record TriggerUserActionCommand(
    string InstanceId,
    string Action,
    object? Payload,
    Dictionary<string, object?>? Metadata,
    string? AssignmentRefId = null) : ICommand<TriggerUserActionResponse>;
