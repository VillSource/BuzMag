using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Organization.Contracts.Services;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApproverResolverService(
    ApprovalDbContext dbContext,
    IPeopleDirectoryService peopleDirectoryService,
    IChainOfCommandService chainOfCommandService,
    ILogger<ApproverResolverService> logger) : IApproverResolverService
{
    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveDirectAsync(
        DirectApproverKind kind,
        IReadOnlyCollection<string> targetIds,
        bool includeActing = true,
        string? documentTypeCode = null,
        CancellationToken cancellationToken = default)
    {
        if (targetIds is null || targetIds.Count == 0)
        {
            return [];
        }

        List<string> normalizedIds = targetIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedIds.Count == 0)
        {
            return [];
        }

        var targets = new List<ApproverTargetDto>();

        switch (kind)
        {
            case DirectApproverKind.User:
                foreach (string userId in normalizedIds)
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

                break;

            case DirectApproverKind.Person:
                foreach (string personRefId in normalizedIds)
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

                break;

            case DirectApproverKind.Position:
                IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> incumbentsByPos =
                    await peopleDirectoryService
                        .GetIncumbentsByPositionRefIdsAsync(normalizedIds, includeActing, cancellationToken: cancellationToken)
                        .ConfigureAwait(false);

                foreach (string positionRefId in normalizedIds)
                {
                    WorkerDirectoryDto? primaryNominalWorker = null;

                    if (incumbentsByPos.TryGetValue(positionRefId, out IReadOnlyList<PositionIncumbentWorkerDto>? incumbents))
                    {
                        foreach (WorkerDirectoryDto worker in incumbents.Select(incumbent => incumbent.Worker))
                        {
                            primaryNominalWorker ??= worker;
                            AddWorkerIfBound(targets, worker, $"Direct:Position:{positionRefId}", null, null);
                        }
                    }

                    IReadOnlyList<ResolvedDelegationDto>? delegations = await TryResolveChainAsync(
                        () => chainOfCommandService.ResolveEffectiveDelegatesAsync(
                            positionRefId,
                            documentTypeCode,
                            cancellationToken: cancellationToken),
                        positionRefId).ConfigureAwait(false);

                    if (delegations is { Count: > 0 })
                    {
                        foreach (ResolvedDelegationDto delegation in delegations)
                        {
                            IReadOnlyList<PositionIncumbentWorkerDto> delegateIncumbents = await peopleDirectoryService
                                .GetPositionIncumbentsAsync(
                                    delegation.DelegatePosition.RefId,
                                    includeActing,
                                    cancellationToken: cancellationToken)
                                .ConfigureAwait(false);

                            foreach (PositionIncumbentWorkerDto delegateIncumbent in delegateIncumbents)
                            {
                                AddWorkerIfBound(
                                    targets,
                                    delegateIncumbent.Worker,
                                    $"Direct:Position:{positionRefId}:Delegate",
                                    primaryNominalWorker?.PersonRefId,
                                    primaryNominalWorker?.FullName);
                            }
                        }
                    }
                }

                break;
        }

        return MergeAndDeduplicate(targets, null);
    }

    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveDocumentActorAsync(
        string workflowInstanceId,
        ApprovalSubjectKind actorRole,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        DocumentActorSnapshot? doc = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.WorkflowInstanceId == workflowInstanceId)
            .Select(x => new DocumentActorSnapshot(
                x.DocumentType,
                x.AnchorPersonRefId,
                x.AnchorUserId,
                x.AnchorName,
                x.InitiatorPersonRefId,
                x.InitiatorUserId,
                x.InitiatorName))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (doc is null)
        {
            LogDocumentNotFoundForWorkflow(workflowInstanceId);
            return [];
        }

        if (actorRole == ApprovalSubjectKind.Anchor)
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

    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveManagerAsync(
        string workflowInstanceId,
        ManagerApproverKind managerKind,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        bool fallbackToOrgUnit = true,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        SubjectContext? context = await LoadSubjectContextAsync(workflowInstanceId, subject, cancellationToken)
            .ConfigureAwait(false);
        if (context is null)
        {
            return [];
        }

        if (managerKind == ManagerApproverKind.EffectiveManager)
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

        PersonDirectoryDto? subjectPerson = await peopleDirectoryService
            .GetPersonByRefIdAsync(context.SubjectPersonRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        string? subjectPositionRefId = subjectPerson?.PrimarySeat?.PositionRefId;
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

    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveOrgUnitAsync(
        string workflowInstanceId,
        OrgUnitApproverScope scope,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        string? specificOrgUnitRefId = null,
        int ancestorLevel = 1,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        SubjectContext? context = await LoadSubjectContextAsync(workflowInstanceId, subject, cancellationToken)
            .ConfigureAwait(false);
        string? documentType = context?.DocumentType;

        if (scope == OrgUnitApproverScope.SpecificOrgUnit)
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

        if (context is null)
        {
            return [];
        }

        PersonDirectoryDto? subjectPerson = await peopleDirectoryService
            .GetPersonByRefIdAsync(context.SubjectPersonRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        WorkerSeatSummaryDto? seat = subjectPerson?.PrimarySeat;
        if (seat is null)
        {
            LogSubjectWithoutPrimarySeat(context.SubjectPersonRefId, workflowInstanceId);
            return [];
        }

        if (scope == OrgUnitApproverScope.SubjectOrgUnit)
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

    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveReportingChainAsync(
        string workflowInstanceId,
        ReportingChainMode mode,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        int? minRankOrder = null,
        string? minLevelCategory = null,
        int maxDepth = 10,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        SubjectContext? context = await LoadSubjectContextAsync(workflowInstanceId, subject, cancellationToken)
            .ConfigureAwait(false);
        if (context is null)
        {
            return [];
        }

        if (mode == ReportingChainMode.AnyInReportingLine)
        {
            int boundedDepth = Math.Clamp(maxDepth, 1, 50);
            IReadOnlyList<ResolvedHumanApprovalStepDto> chain = await peopleDirectoryService
                .ResolveApprovalChainAsync(
                    context.SubjectPersonRefId,
                    documentTypeCode: context.DocumentType,
                    maxDepth: boundedDepth,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var targets = new List<ApproverTargetDto>();
            foreach (ResolvedHumanApprovalStepDto step in chain)
            {
                IReadOnlyList<ApproverTargetDto> stepTargets = await MapResolvedHumanApproverAsync(
                    step.Resolution,
                    includeDelegates,
                    $"ReportingChain:Step{step.StepOrder}",
                    cancellationToken).ConfigureAwait(false);
                targets.AddRange(stepTargets);
            }

            return MergeAndDeduplicate(targets, null);
        }

        ResolvedHumanApproverDto? gradeMatch = await peopleDirectoryService
            .ResolveApproverByMinJobGradeAsync(
                context.SubjectPersonRefId,
                minRankOrder: minRankOrder,
                minJobLevelCategory: minLevelCategory,
                documentTypeCode: context.DocumentType,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (gradeMatch is null)
        {
            return [];
        }

        return await MapResolvedHumanApproverAsync(
            gradeMatch,
            includeDelegates,
            "ReportingChain:MinJobGrade",
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveByAuthorityLimitAsync(
        string workflowInstanceId,
        decimal requiredAmount,
        string currency,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        if (string.IsNullOrWhiteSpace(currency))
        {
            return [];
        }

        SubjectContext? context = await LoadSubjectContextAsync(workflowInstanceId, subject, cancellationToken)
            .ConfigureAwait(false);
        if (context is null)
        {
            return [];
        }

        string normalizedCurrency = currency.Trim().ToUpperInvariant();
        ResolvedHumanApproverDto? resolved = await peopleDirectoryService
            .ResolveApproverByAmountLimitAsync(
                context.SubjectPersonRefId,
                requiredAmount,
                normalizedCurrency,
                documentTypeCode: context.DocumentType,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (resolved is null)
        {
            return [];
        }

        return await MapResolvedHumanApproverAsync(
            resolved,
            includeDelegates,
            $"AuthorityLimit:{requiredAmount:0.##}{normalizedCurrency}",
            cancellationToken).ConfigureAwait(false);
    }

    public IReadOnlyList<ApproverTargetDto> MergeAndDeduplicate(
        IEnumerable<ApproverTargetDto>? existing,
        IEnumerable<ApproverTargetDto>? additional)
    {
        var result = new List<ApproverTargetDto>();
        var seenUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AppendRange(IEnumerable<ApproverTargetDto>? source)
        {
            if (source is null)
            {
                return;
            }

            foreach (ApproverTargetDto item in source)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.UserId))
                {
                    continue;
                }

                string trimmedUserId = item.UserId.Trim();
                if (seenUserIds.Add(trimmedUserId))
                {
                    result.Add(item with { UserId = trimmedUserId });
                }
            }
        }

        AppendRange(existing);
        AppendRange(additional);

        return result;
    }

    private async Task<SubjectContext?> LoadSubjectContextAsync(
        string workflowInstanceId,
        ApprovalSubjectKind subject,
        CancellationToken cancellationToken)
    {
        DocumentActorSnapshot? doc = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.WorkflowInstanceId == workflowInstanceId)
            .Select(x => new DocumentActorSnapshot(
                x.DocumentType,
                x.AnchorPersonRefId,
                x.AnchorUserId,
                x.AnchorName,
                x.InitiatorPersonRefId,
                x.InitiatorUserId,
                x.InitiatorName))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (doc is null)
        {
            LogDocumentNotFoundForWorkflow(workflowInstanceId);
            return null;
        }

        string? subjectPersonRefId = subject == ApprovalSubjectKind.Anchor
            ? doc.AnchorPersonRefId
            : doc.InitiatorPersonRefId;

        if (string.IsNullOrWhiteSpace(subjectPersonRefId) && subject == ApprovalSubjectKind.Initiator)
        {
            PersonDirectoryDto? initiatorPerson = await peopleDirectoryService
                .GetPersonByUserIdAsync(doc.InitiatorUserId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            subjectPersonRefId = initiatorPerson?.PersonRefId;
        }

        if (string.IsNullOrWhiteSpace(subjectPersonRefId))
        {
            LogSubjectPersonMissing(workflowInstanceId, subject);
            return null;
        }

        return new SubjectContext(subjectPersonRefId, doc.DocumentType);
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> MapResolvedHumanApproverAsync(
        ResolvedHumanApproverDto resolved,
        bool includeDelegates,
        string ruleName,
        CancellationToken cancellationToken)
    {
        var targets = new List<ApproverTargetDto>();

        if (resolved.IsDelegated)
        {
            IReadOnlyList<PositionIncumbentWorkerDto> nominalIncumbents = await peopleDirectoryService
                .GetPositionIncumbentsAsync(
                    resolved.NominalManagerPosition.RefId,
                    includeActing: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            WorkerDirectoryDto? primaryNominal = nominalIncumbents.Count > 0 ? nominalIncumbents[0].Worker : null;

            if (includeDelegates)
            {
                foreach (WorkerDirectoryDto delegateWorker in resolved.EffectiveApproverWorkers)
                {
                    AddWorkerIfBound(
                        targets,
                        delegateWorker,
                        $"{ruleName}:Delegate",
                        primaryNominal?.PersonRefId,
                        primaryNominal?.FullName);
                }
            }

            foreach (PositionIncumbentWorkerDto nominal in nominalIncumbents)
            {
                AddWorkerIfBound(targets, nominal.Worker, ruleName, null, null);
            }
        }
        else
        {
            foreach (WorkerDirectoryDto worker in resolved.EffectiveApproverWorkers)
            {
                AddWorkerIfBound(targets, worker, ruleName, null, null);
            }
        }

        return MergeAndDeduplicate(targets, null);
    }

    private async Task<IReadOnlyList<ApproverTargetDto>> ResolvePositionWithOptionalDelegatesAsync(
        string positionRefId,
        string? documentTypeCode,
        bool includeDelegates,
        string ruleName,
        CancellationToken cancellationToken)
    {
        var targets = new List<ApproverTargetDto>();

        IReadOnlyList<PositionIncumbentWorkerDto> nominalIncumbents = await peopleDirectoryService
            .GetPositionIncumbentsAsync(positionRefId, includeActing: true, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        WorkerDirectoryDto? primaryNominal = nominalIncumbents.Count > 0 ? nominalIncumbents[0].Worker : null;

        if (includeDelegates)
        {
            IReadOnlyList<ResolvedDelegationDto>? delegations = await TryResolveChainAsync(
                () => chainOfCommandService.ResolveEffectiveDelegatesAsync(
                    positionRefId,
                    documentTypeCode,
                    cancellationToken: cancellationToken),
                positionRefId).ConfigureAwait(false);

            if (delegations is { Count: > 0 })
            {
                foreach (ResolvedDelegationDto delegation in delegations)
                {
                    IReadOnlyList<PositionIncumbentWorkerDto> delegateIncumbents = await peopleDirectoryService
                        .GetPositionIncumbentsAsync(
                            delegation.DelegatePosition.RefId,
                            includeActing: true,
                            cancellationToken: cancellationToken)
                        .ConfigureAwait(false);

                    foreach (PositionIncumbentWorkerDto delegateIncumbent in delegateIncumbents)
                    {
                        AddWorkerIfBound(
                            targets,
                            delegateIncumbent.Worker,
                            $"{ruleName}:Delegate",
                            primaryNominal?.PersonRefId,
                            primaryNominal?.FullName);
                    }
                }
            }
        }

        foreach (PositionIncumbentWorkerDto nominal in nominalIncumbents)
        {
            AddWorkerIfBound(targets, nominal.Worker, ruleName, null, null);
        }

        return MergeAndDeduplicate(targets, null);
    }

    private void AddWorkerIfBound(
        List<ApproverTargetDto> targets,
        WorkerDirectoryDto worker,
        string ruleName,
        string? delegatedFromPersonRefId,
        string? delegatedFromName)
    {
        if (string.IsNullOrWhiteSpace(worker.UserId))
        {
            LogPersonWithoutUserId(worker.PersonRefId, worker.FullName, ruleName);
            return;
        }

        string displayName = !string.IsNullOrWhiteSpace(worker.FullName)
            ? worker.FullName
            : worker.PersonRefId;

        targets.Add(new ApproverTargetDto(
            UserId: worker.UserId,
            PersonRefId: worker.PersonRefId,
            DisplayName: displayName,
            ResolvedByRule: ruleName,
            DelegatedFromPersonRefId: delegatedFromPersonRefId,
            DelegatedFromName: delegatedFromName));
    }

    private async Task<T?> TryResolveChainAsync<T>(Func<Task<T>> action, string referenceId)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (NotFoundException)
        {
            LogOrgReferenceNotFound(referenceId);
            return default;
        }
    }

    private sealed record DocumentActorSnapshot(
        string DocumentType,
        string AnchorPersonRefId,
        string? AnchorUserId,
        string? AnchorName,
        string? InitiatorPersonRefId,
        string InitiatorUserId,
        string? InitiatorName);

    private sealed record SubjectContext(string SubjectPersonRefId, string DocumentType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Approver resolution skipped person {PersonRefId} ({FullName}) for rule {RuleName} because no Identity UserId is bound.")]
    private partial void LogPersonWithoutUserId(string personRefId, string? fullName, string ruleName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Person {PersonRefId} was not found during direct approver resolution.")]
    private partial void LogPersonNotFound(string personRefId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "ApprovalDocument was not found for WorkflowInstanceId {WorkflowInstanceId}.")]
    private partial void LogDocumentNotFoundForWorkflow(string workflowInstanceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not resolve subject PersonRefId for WorkflowInstanceId {WorkflowInstanceId} (Subject={Subject}).")]
    private partial void LogSubjectPersonMissing(string workflowInstanceId, ApprovalSubjectKind subject);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Subject person {PersonRefId} has no active primary seat for WorkflowInstanceId {WorkflowInstanceId}.")]
    private partial void LogSubjectWithoutPrimarySeat(string personRefId, string workflowInstanceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Organization reference {ReferenceId} was not found during chain-of-command resolution.")]
    private partial void LogOrgReferenceNotFound(string referenceId);
}
