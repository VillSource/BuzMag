using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;

public sealed class DirectManagerActorTargetResolver(
    NotifyActorResolutionHelper helper,
    IPeopleDirectoryService peopleDirectoryService) : INotifyActorTargetResolver
{
    public UserActorType ActorType => UserActorType.DirectManager;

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

        ResolvedHumanApproverDto? manager = await peopleDirectoryService
            .ResolveEffectiveManagerAsync(
                requesterPersonRefId: person.PersonRefId,
                fallbackToOuManager: false,
                climbToFirstActive: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (manager is null)
        {
            return [];
        }

        string source = manager.IsDelegated
            ? $"{nameof(UserActorType.DirectManager)}:Delegated"
            : nameof(UserActorType.DirectManager);

        return manager.EffectiveApproverWorkers
            .Select(worker => worker.ToNotifyTarget(
                manager.EffectiveApproverPosition,
                manager.EffectiveApproverPosition.OrgUnitRefId,
                source,
                stepOrder: 1))
            .ToArray();
    }
}
