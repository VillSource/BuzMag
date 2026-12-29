using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

/// <summary>
/// Raised by <c>NotifyForAction</c> with raw data extracted from the workflow execution context.
/// </summary>
public sealed record NotifyForActionRequested(
    string ActorType,
    string? ActorId,
    string WorkflowInstanceId,
    string? CorrelationId) : IRequest;
