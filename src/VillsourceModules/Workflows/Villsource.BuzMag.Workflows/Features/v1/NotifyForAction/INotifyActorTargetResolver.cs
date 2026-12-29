using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Strategy interface for resolving notification targets for a specific <see cref="UserActorType"/>.
/// </summary>
public interface INotifyActorTargetResolver
{
    UserActorType ActorType { get; }

    Task<IReadOnlyList<NotifyTargetDto>> ResolveAsync(
        NotifyForActionRequested request,
        CancellationToken cancellationToken = default);
}
