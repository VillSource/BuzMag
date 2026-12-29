using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;

public sealed class DirectUserActorTargetResolver : INotifyActorTargetResolver
{
    public UserActorType ActorType => UserActorType.DirectUser;

    public Task<IReadOnlyList<NotifyTargetDto>> ResolveAsync(
        NotifyForActionRequested request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        throw new NotImplementedException("Resolving targets for actor type 'DirectUser' is not implemented yet.");
    }
}
