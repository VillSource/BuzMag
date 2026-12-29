using Villsource.BuzMag.Workflows.Contracts.v1;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Factory that returns the <see cref="INotifyActorTargetResolver"/> registered for a given <see cref="UserActorType"/>.
/// </summary>
public interface INotifyActorTargetResolverFactory
{
    INotifyActorTargetResolver GetResolver(UserActorType actorType);
}
