using FSH.Framework.Eventing.Abstractions;

namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// The workflow has reached a user action wait. The assignment ID is the stable
/// internal event ID. Inbox entries use a separate stable key on redelivery.
/// </summary>
public sealed record UserActionWorkflowWaited(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    string WorkflowInstanceId,
    Guid AssigneeUserId,
    string Title,
    string? Message,
    string? SourceUrl,
    string TaskRefId,
    string AssignmentRefId) : IIntegrationEvent;
