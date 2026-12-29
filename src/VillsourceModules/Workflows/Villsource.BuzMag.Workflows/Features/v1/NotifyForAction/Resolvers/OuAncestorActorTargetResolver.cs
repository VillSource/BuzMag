using Villsource.BuzMag.Organization.Contracts.Services;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;

public sealed class OuAncestorActorTargetResolver(
    NotifyActorResolutionHelper helper,
    IChainOfCommandService chainOfCommandService,
    IPeopleDirectoryService peopleDirectoryService) : INotifyActorTargetResolver
{
    public UserActorType ActorType => UserActorType.OuAncestor;

    public async Task<IReadOnlyList<NotifyTargetDto>> ResolveAsync(
        NotifyForActionRequested request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        PersonDirectoryDto? person = await helper
            .ResolveAnchorPersonAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (person?.PrimarySeat is null)
        {
            return [];
        }

        IReadOnlyList<OuLeadershipStepDto> chain = await chainOfCommandService
            .ResolveOuLeadershipChainAsync(
                orgUnitRefId: person.PrimarySeat.OrgUnitRefId,
                onlyUnitsWithManager: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (chain.Count == 0)
        {
            return [];
        }

        string[] managerPositionRefIds = chain
            .Where(step => step.ManagerPosition is not null)
            .Select(step => step.ManagerPosition!.RefId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (managerPositionRefIds.Length == 0)
        {
            return [];
        }

        IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> incumbentsMap =
            await peopleDirectoryService
                .GetIncumbentsByPositionRefIdsAsync(
                    positionRefIds: managerPositionRefIds,
                    includeActing: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

        var targets = new List<NotifyTargetDto>();
        foreach (OuLeadershipStepDto step in chain)
        {
            if (step.ManagerPosition is null)
            {
                continue;
            }

            if (!incumbentsMap.TryGetValue(step.ManagerPosition.RefId, out IReadOnlyList<PositionIncumbentWorkerDto>? incumbents))
            {
                continue;
            }

            foreach (PositionIncumbentWorkerDto incumbent in incumbents)
            {
                targets.Add(incumbent.Worker.ToNotifyTarget(
                    step.ManagerPosition,
                    step.OuRefId,
                    nameof(UserActorType.OuAncestor),
                    stepOrder: step.StepsFromStart + 1));
            }
        }

        return targets;
    }
}
