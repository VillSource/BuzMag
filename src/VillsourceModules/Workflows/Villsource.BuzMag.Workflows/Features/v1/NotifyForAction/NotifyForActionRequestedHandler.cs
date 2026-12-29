using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Resolves notification targets by <see cref="UserActorType"/> using <see cref="INotifyActorTargetResolverFactory"/>.
/// </summary>
public sealed partial class NotifyForActionRequestedHandler(
    INotifyActorTargetResolverFactory resolverFactory,
    ILogger<NotifyForActionRequestedHandler> logger)
    : IRequestHandler<NotifyForActionRequested>
{
    public async ValueTask<Unit> Handle(
        NotifyForActionRequested request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse(request.ActorType, ignoreCase: true, out UserActorType actorType))
        {
            throw new ArgumentException(
                $"Unsupported actor type '{request.ActorType}'.",
                nameof(request));
        }

        INotifyActorTargetResolver resolver = resolverFactory.GetResolver(actorType);
        IReadOnlyList<NotifyTargetDto> targets = await resolver
            .ResolveAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (targets.Count == 0)
        {
            LogNoTargetsResolved(logger, request.WorkflowInstanceId, actorType, request.ActorId);
            return Unit.Value;
        }

        LogTargetsResolved(logger, targets.Count, request.WorkflowInstanceId, actorType, request.ActorId);

        return Unit.Value;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No notification targets resolved for workflow instance {WorkflowInstanceId}, actor type {ActorType}, actor id {ActorId}.")]
    private static partial void LogNoTargetsResolved(
        ILogger logger,
        string workflowInstanceId,
        UserActorType actorType,
        string? actorId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Resolved {TargetCount} notification target(s) for workflow instance {WorkflowInstanceId}, actor type {ActorType}, actor id {ActorId}.")]
    private static partial void LogTargetsResolved(
        ILogger logger,
        int targetCount,
        string workflowInstanceId,
        UserActorType actorType,
        string? actorId);
}
