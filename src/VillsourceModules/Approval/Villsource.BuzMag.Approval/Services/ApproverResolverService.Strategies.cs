using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApproverResolverService
{
    private static List<string> NormalizeDistinctTargetIds(IReadOnlyCollection<string>? targetIds)
    {
        if (targetIds is null || targetIds.Count == 0)
        {
            return [];
        }

        return targetIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<List<ApproverTargetDto>> ResolveDirectUsersAsync(
        List<string> userIds,
        CancellationToken cancellationToken)
    {
        var targets = new List<ApproverTargetDto>();

        foreach (string userId in userIds)
        {
            PersonDirectoryDto? person = await peopleDirectoryService
                .GetPersonByUserIdAsync(userId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            string displayName = person is not null && !string.IsNullOrWhiteSpace(person.FullName)
                ? person.FullName
                : userId;

            targets.Add(new ApproverTargetDto(
                UserId: userId,
                PersonRefId: person?.PersonRefId,
                DisplayName: displayName,
                ResolvedByRule: "Direct:User"));
        }

        return targets;
    }

    private async Task<List<ApproverTargetDto>> ResolveDirectPersonsAsync(
        List<string> personRefIds,
        CancellationToken cancellationToken)
    {
        var targets = new List<ApproverTargetDto>();

        foreach (string personRefId in personRefIds)
        {
            PersonDirectoryDto? person = await peopleDirectoryService
                .GetPersonByRefIdAsync(personRefId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (person is null)
            {
                LogPersonNotFound(personRefId);
                continue;
            }

            if (string.IsNullOrWhiteSpace(person.UserId))
            {
                LogPersonWithoutUserId(person.PersonRefId, person.FullName, "Direct:Person");
                continue;
            }

            targets.Add(new ApproverTargetDto(
                UserId: person.UserId,
                PersonRefId: person.PersonRefId,
                DisplayName: string.IsNullOrWhiteSpace(person.FullName) ? person.PersonRefId : person.FullName,
                ResolvedByRule: "Direct:Person"));
        }

        return targets;
    }

    private async Task<List<ApproverTargetDto>> ResolveDirectPositionsAsync(
        List<string> positionRefIds,
        bool includeActing,
        string? documentTypeCode,
        CancellationToken cancellationToken)
    {
        var targets = new List<ApproverTargetDto>();

        IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> incumbentsByPos =
            await peopleDirectoryService
                .GetIncumbentsByPositionRefIdsAsync(positionRefIds, includeActing, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

        foreach (string positionRefId in positionRefIds)
        {
            WorkerDirectoryDto? primaryNominalWorker = AddNominalPositionWorkers(
                targets,
                incumbentsByPos,
                positionRefId);

            await AddPositionDelegateWorkersAsync(
                targets,
                positionRefId,
                documentTypeCode,
                includeActing,
                $"Direct:Position:{positionRefId}:Delegate",
                primaryNominalWorker,
                cancellationToken).ConfigureAwait(false);
        }

        return targets;
    }

    private WorkerDirectoryDto? AddNominalPositionWorkers(
        List<ApproverTargetDto> targets,
        IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> incumbentsByPos,
        string positionRefId)
    {
        WorkerDirectoryDto? primaryNominalWorker = null;

        if (!incumbentsByPos.TryGetValue(positionRefId, out IReadOnlyList<PositionIncumbentWorkerDto>? incumbents))
        {
            return null;
        }

        foreach (WorkerDirectoryDto worker in incumbents.Select(incumbent => incumbent.Worker))
        {
            primaryNominalWorker ??= worker;
            AddWorkerIfBound(targets, worker, $"Direct:Position:{positionRefId}", null, null);
        }

        return primaryNominalWorker;
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveAnchorActorAsync(
        DocumentActorSnapshot doc,
        CancellationToken cancellationToken)
    {
        string? userId = doc.AnchorUserId;
        string? displayName = doc.AnchorName;

        if (string.IsNullOrWhiteSpace(userId))
        {
            PersonDirectoryDto? anchorPerson = await peopleDirectoryService
                .GetPersonByRefIdAsync(doc.AnchorPersonRefId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            userId = anchorPerson?.UserId;
            displayName ??= anchorPerson?.FullName;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            LogPersonWithoutUserId(doc.AnchorPersonRefId, displayName, "DocumentActor:Anchor");
            return [];
        }

        return
        [
            new ApproverTargetDto(
                UserId: userId,
                PersonRefId: doc.AnchorPersonRefId,
                DisplayName: string.IsNullOrWhiteSpace(displayName) ? doc.AnchorPersonRefId : displayName,
                ResolvedByRule: "DocumentActor:Anchor"),
        ];
    }

    private static IReadOnlyList<ApproverTargetDto> BuildInitiatorActorResult(DocumentActorSnapshot doc)
    {
        string initiatorDisplayName = !string.IsNullOrWhiteSpace(doc.InitiatorName)
            ? doc.InitiatorName
            : doc.InitiatorPersonRefId ?? doc.InitiatorUserId;

        return
        [
            new ApproverTargetDto(
                UserId: doc.InitiatorUserId,
                PersonRefId: doc.InitiatorPersonRefId,
                DisplayName: initiatorDisplayName,
                ResolvedByRule: "DocumentActor:Initiator"),
        ];
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveEffectiveManagerAsync(
        SubjectContext context,
        bool fallbackToOrgUnit,
        bool includeDelegates,
        CancellationToken cancellationToken)
    {
        ResolvedHumanApproverDto? resolved = await peopleDirectoryService
            .ResolveEffectiveManagerAsync(
                context.SubjectPersonRefId,
                documentTypeCode: context.DocumentType,
                fallbackToOuManager: fallbackToOrgUnit,
                climbToFirstActive: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (resolved is null)
        {
            return [];
        }

        return await MapResolvedHumanApproverAsync(
            resolved,
            includeDelegates,
            $"Manager:Effective:{resolved.ResolutionSource}",
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveLineManagerAsync(
        SubjectContext context,
        string workflowInstanceId,
        ManagerApproverKind managerKind,
        bool includeDelegates,
        CancellationToken cancellationToken)
    {
        WorkerSeatSummaryDto? seat = await LoadSubjectPrimarySeatAsync(
            context.SubjectPersonRefId,
            workflowInstanceId,
            cancellationToken).ConfigureAwait(false);

        if (seat is null)
        {
            return [];
        }

        string subjectPositionRefId = seat.PositionRefId;
        if (string.IsNullOrWhiteSpace(subjectPositionRefId))
        {
            LogSubjectWithoutPrimarySeat(context.SubjectPersonRefId, workflowInstanceId);
            return [];
        }

        ChainOfCommandPositionDto? managerPosition = managerKind == ManagerApproverKind.DirectManager
            ? await TryResolveChainAsync(
                () => chainOfCommandService.ResolveDirectManagerAsync(
                    subjectPositionRefId,
                    climbToFirstActive: true,
                    cancellationToken: cancellationToken),
                subjectPositionRefId).ConfigureAwait(false)
            : await TryResolveChainAsync(
                () => chainOfCommandService.ResolveDottedLineManagerAsync(
                    subjectPositionRefId,
                    cancellationToken: cancellationToken),
                subjectPositionRefId).ConfigureAwait(false);

        if (managerPosition is null)
        {
            return [];
        }

        string ruleName = managerKind == ManagerApproverKind.DirectManager
            ? "Manager:Direct"
            : "Manager:DottedLine";

        return await ResolvePositionWithOptionalDelegatesAsync(
            managerPosition.RefId,
            context.DocumentType,
            includeDelegates,
            ruleName,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveSpecificOrgUnitAsync(
        string? specificOrgUnitRefId,
        string? documentType,
        bool includeDelegates,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(specificOrgUnitRefId))
        {
            return [];
        }

        string trimmedOuRefId = specificOrgUnitRefId.Trim();
        OuManagerResolutionDto? specificResolution = await TryResolveChainAsync(
            () => chainOfCommandService.ResolveOuManagerFromOrgUnitAsync(
                trimmedOuRefId,
                startFromParent: false,
                cancellationToken: cancellationToken),
            trimmedOuRefId).ConfigureAwait(false);

        if (specificResolution?.ManagerPosition is null)
        {
            return [];
        }

        return await ResolvePositionWithOptionalDelegatesAsync(
            specificResolution.ManagerPosition.RefId,
            documentType,
            includeDelegates,
            $"OrgUnit:Specific:{specificResolution.ResolvedOrgUnitCode}",
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveSubjectOrgUnitAsync(
        WorkerSeatSummaryDto seat,
        string? documentType,
        bool includeDelegates,
        CancellationToken cancellationToken)
    {
        OuManagerResolutionDto? subjectOuRes = await TryResolveChainAsync(
            () => chainOfCommandService.ResolveOuManagerFromPositionAsync(
                seat.PositionRefId,
                excludeSelf: true,
                cancellationToken: cancellationToken),
            seat.PositionRefId).ConfigureAwait(false);

        if (subjectOuRes?.ManagerPosition is null)
        {
            return [];
        }

        return await ResolvePositionWithOptionalDelegatesAsync(
            subjectOuRes.ManagerPosition.RefId,
            documentType,
            includeDelegates,
            $"OrgUnit:Subject:{subjectOuRes.ResolvedOrgUnitCode}",
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolveAncestorOrgUnitAsync(
        WorkerSeatSummaryDto seat,
        int ancestorLevel,
        string? documentType,
        bool includeDelegates,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<OuLeadershipStepDto>? leadershipChain = await TryResolveChainAsync(
            () => chainOfCommandService.ResolveOuLeadershipChainAsync(
                seat.OrgUnitRefId,
                onlyUnitsWithManager: true,
                cancellationToken: cancellationToken),
            seat.OrgUnitRefId).ConfigureAwait(false);

        if (leadershipChain is null || leadershipChain.Count == 0)
        {
            return [];
        }

        int minSteps = Math.Max(1, ancestorLevel);
        OuLeadershipStepDto? chosenStep = leadershipChain.FirstOrDefault(s =>
                s.StepsFromStart >= minSteps && s.ManagerPosition is not null)
            ?? leadershipChain.LastOrDefault(s => s.ManagerPosition is not null);

        if (chosenStep?.ManagerPosition is null)
        {
            return [];
        }

        return await ResolvePositionWithOptionalDelegatesAsync(
            chosenStep.ManagerPosition.RefId,
            documentType,
            includeDelegates,
            $"OrgUnit:Ancestor:{chosenStep.OuCode}",
            cancellationToken).ConfigureAwait(false);
    }
}
