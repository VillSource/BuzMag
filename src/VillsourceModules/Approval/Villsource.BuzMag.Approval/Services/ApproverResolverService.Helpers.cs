using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApproverResolverService
{
    private async Task<DocumentActorSnapshot?> LoadDocumentActorSnapshotAsync(
        string workflowInstanceId,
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
        }

        return doc;
    }

    private async Task<SubjectContext?> LoadSubjectContextAsync(
        string workflowInstanceId,
        ApprovalSubjectKind subject,
        CancellationToken cancellationToken)
    {
        DocumentActorSnapshot? doc = await LoadDocumentActorSnapshotAsync(workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);
        if (doc is null)
        {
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

    private async Task<WorkerSeatSummaryDto?> LoadSubjectPrimarySeatAsync(
        string subjectPersonRefId,
        string workflowInstanceId,
        CancellationToken cancellationToken)
    {
        PersonDirectoryDto? subjectPerson = await peopleDirectoryService
            .GetPersonByRefIdAsync(subjectPersonRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        WorkerSeatSummaryDto? seat = subjectPerson?.PrimarySeat;
        if (seat is null)
        {
            LogSubjectWithoutPrimarySeat(subjectPersonRefId, workflowInstanceId);
        }

        return seat;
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
            await AddPositionDelegateWorkersAsync(
                targets,
                positionRefId,
                documentTypeCode,
                includeActing: true,
                $"{ruleName}:Delegate",
                primaryNominal,
                cancellationToken).ConfigureAwait(false);
        }

        foreach (PositionIncumbentWorkerDto nominal in nominalIncumbents)
        {
            AddWorkerIfBound(targets, nominal.Worker, ruleName, null, null);
        }

        return MergeAndDeduplicate(targets, null);
    }

    private async Task AddPositionDelegateWorkersAsync(
        List<ApproverTargetDto> targets,
        string positionRefId,
        string? documentTypeCode,
        bool includeActing,
        string delegateRuleName,
        WorkerDirectoryDto? primaryNominalWorker,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ResolvedDelegationDto>? delegations = await TryResolveChainAsync(
            () => chainOfCommandService.ResolveEffectiveDelegatesAsync(
                positionRefId,
                documentTypeCode,
                cancellationToken: cancellationToken),
            positionRefId).ConfigureAwait(false);

        if (delegations is not { Count: > 0 })
        {
            return;
        }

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
                    delegateRuleName,
                    primaryNominalWorker?.PersonRefId,
                    primaryNominalWorker?.FullName);
            }
        }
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
