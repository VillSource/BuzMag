using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.ObjectStatus;

/// <summary>
/// Raised by <c>UpdateObjectStatusActivity</c> with raw data extracted from the workflow execution context.
/// </summary>
public sealed record UpdateObjectStatusRequested(
    string SourceName,
    string ObjectType,
    string CorrelationId,
    string WorkflowInstanceId,
    string Status,
    string? Reason,
    Dictionary<string, object?>? Context) : IRequest;
