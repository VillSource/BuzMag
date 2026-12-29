using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Contracts.v1.ObjectStatus;

namespace Villsource.BuzMag.Workflows.Features.v1.ObjectStatus;

/// <summary>
/// Validates and publishes <see cref="WorkflowStatusUpdatedIntegrationEvent"/>
/// in response to <see cref="UpdateObjectStatusRequested"/>.
/// </summary>
public sealed class UpdateObjectStatusRequestedHandler(
    IEventBus eventBus,
    TimeProvider? timeProvider = null)
    : IRequestHandler<UpdateObjectStatusRequested>
{
    private const string EventSource = "Workflows";

    public async ValueTask<Unit> Handle(
        UpdateObjectStatusRequested notification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        ArgumentException.ThrowIfNullOrWhiteSpace(notification.Status);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.SourceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.ObjectType);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.CorrelationId);

        DateTime occurredOnUtc = (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

        var integrationEvent = new WorkflowStatusUpdatedIntegrationEvent(
            Id: Guid.CreateVersion7(),
            OccurredOnUtc: occurredOnUtc,
            TenantId: "-",
            CorrelationId: notification.CorrelationId,
            Source: EventSource,
            SourceName: notification.SourceName,
            ObjectType: notification.ObjectType,
            WorkflowDefinitionId: "-",
            WorkflowInstanceId: notification.WorkflowInstanceId,
            Status: notification.Status,
            Reason: NormalizeOptionalString(notification.Reason),
            Context: notification.Context,
            Revision: -1);

        await eventBus.PublishAsync(integrationEvent, cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }

    private static string? NormalizeOptionalString(string? txt) =>
        string.IsNullOrWhiteSpace(txt) ? null : txt.Trim();
}