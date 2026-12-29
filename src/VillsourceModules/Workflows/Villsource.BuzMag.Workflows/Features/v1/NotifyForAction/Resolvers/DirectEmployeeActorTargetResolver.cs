using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;

public sealed class DirectEmployeeActorTargetResolver(
    NotifyActorResolutionHelper helper) : INotifyActorTargetResolver
{
    public UserActorType ActorType => UserActorType.DirectEmployee;

    public async Task<IReadOnlyList<NotifyTargetDto>> ResolveAsync(
        NotifyForActionRequested request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        PersonDirectoryDto? person = await helper
            .ResolveAnchorPersonAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (person is null)
        {
            return [];
        }

        return [person.ToNotifyTarget(nameof(UserActorType.DirectEmployee))];
    }
}
