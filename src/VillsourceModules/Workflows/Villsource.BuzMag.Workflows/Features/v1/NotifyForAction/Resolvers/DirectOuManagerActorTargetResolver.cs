using Villsource.BuzMag.Organization.Contracts.Services;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;

public sealed class DirectOuManagerActorTargetResolver(
    NotifyActorResolutionHelper helper,
    IChainOfCommandService chainOfCommandService,
    IPeopleDirectoryService peopleDirectoryService) : INotifyActorTargetResolver
{
    public UserActorType ActorType => UserActorType.DirectOuManager;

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

        OuManagerResolutionDto? ouManager = await chainOfCommandService
            .ResolveOuManagerFromPositionAsync(
                positionRefId: person.PrimarySeat.PositionRefId,
                excludeSelf: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (ouManager is null)
        {
            return [];
        }

        IReadOnlyList<PositionIncumbentWorkerDto> incumbents = await peopleDirectoryService
            .GetPositionIncumbentsAsync(
                positionRefId: ouManager.ManagerPosition.RefId,
                includeActing: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return incumbents
            .Select(incumbent => incumbent.Worker.ToNotifyTarget(
                ouManager.ManagerPosition,
                ouManager.ResolvedOrgUnitRefId,
                nameof(UserActorType.DirectOuManager),
                stepOrder: ouManager.StepsCrawledUp + 1))
            .ToArray();
    }
}
