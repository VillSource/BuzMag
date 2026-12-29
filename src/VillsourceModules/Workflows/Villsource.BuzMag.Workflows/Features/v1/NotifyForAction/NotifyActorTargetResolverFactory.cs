using Villsource.BuzMag.Workflows.Contracts.v1;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Default factory implementation backed by DI-registered <see cref="INotifyActorTargetResolver"/> instances.
/// </summary>
public sealed class NotifyActorTargetResolverFactory : INotifyActorTargetResolverFactory
{
    private readonly Dictionary<UserActorType, INotifyActorTargetResolver> _resolvers;

    public NotifyActorTargetResolverFactory(IEnumerable<INotifyActorTargetResolver> resolvers)
    {
        ArgumentNullException.ThrowIfNull(resolvers);

        _resolvers = resolvers.ToDictionary(r => r.ActorType);
    }

    public INotifyActorTargetResolver GetResolver(UserActorType actorType)
    {
        if (_resolvers.TryGetValue(actorType, out INotifyActorTargetResolver? resolver))
        {
            return resolver;
        }

        throw new NotSupportedException($"No notify actor target resolver is registered for actor type '{actorType}'.");
    }
}
