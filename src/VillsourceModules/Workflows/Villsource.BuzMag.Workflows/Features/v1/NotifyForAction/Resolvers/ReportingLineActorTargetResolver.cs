using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;

public sealed class ReportingLineActorTargetResolver(
    NotifyActorResolutionHelper helper,
    IPeopleDirectoryService peopleDirectoryService) : INotifyActorTargetResolver
{
    public UserActorType ActorType => UserActorType.ReportingLine;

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

        IReadOnlyList<ResolvedHumanApprovalStepDto> steps = await peopleDirectoryService
            .ResolveApprovalChainAsync(
                requesterPersonRefId: person.PersonRefId,
                fallbackToOuManager: false,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (steps.Count == 0)
        {
            return [];
        }

        var targets = new List<NotifyTargetDto>();
        foreach (ResolvedHumanApprovalStepDto step in steps)
        {
            string source = step.Resolution.IsDelegated
                ? $"{nameof(UserActorType.ReportingLine)}:Delegated"
                : nameof(UserActorType.ReportingLine);

            foreach (WorkerDirectoryDto worker in step.Resolution.EffectiveApproverWorkers)
            {
                targets.Add(worker.ToNotifyTarget(
                    step.Resolution.EffectiveApproverPosition,
                    step.Resolution.EffectiveApproverPosition.OrgUnitRefId,
                    source,
                    stepOrder: step.StepOrder));
            }
        }

        return targets;
    }
}
