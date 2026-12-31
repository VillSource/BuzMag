using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Organization.Contracts.Services;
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
        List<string> normalizedIds = NormalizeDistinctTargetIds(targetIds);
        if (normalizedIds.Count == 0)
        {
            return [];
        }

        List<ApproverTargetDto> targets = kind switch
        {
            DirectApproverKind.User => await ResolveDirectUsersAsync(normalizedIds, cancellationToken).ConfigureAwait(false),
            DirectApproverKind.Person => await ResolveDirectPersonsAsync(normalizedIds, cancellationToken).ConfigureAwait(false),
            DirectApproverKind.Position => await ResolveDirectPositionsAsync(
                normalizedIds,
                includeActing,
                documentTypeCode,
                cancellationToken).ConfigureAwait(false),
            _ => [],
        };

        return MergeAndDeduplicate(targets, null);
    }

    public async Task<IReadOnlyList<ApproverTargetDto>> ResolveDocumentActorAsync(
        string workflowInstanceId,
        ApprovalSubjectKind actorRole,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowInstanceId);

        DocumentActorSnapshot? doc = await LoadDocumentActorSnapshotAsync(workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);
        if (doc is null)
        {
            return [];
        }

        return actorRole == ApprovalSubjectKind.Anchor
            ? await ResolveAnchorActorAsync(doc, cancellationToken).ConfigureAwait(false)
            : BuildInitiatorActorResult(doc);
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

        return managerKind == ManagerApproverKind.EffectiveManager
            ? await ResolveEffectiveManagerAsync(context, fallbackToOrgUnit, includeDelegates, cancellationToken)
                .ConfigureAwait(false)
            : await ResolveLineManagerAsync(context, workflowInstanceId, managerKind, includeDelegates, cancellationToken)
                .ConfigureAwait(false);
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

        if (scope == OrgUnitApproverScope.SpecificOrgUnit)
        {
            return await ResolveSpecificOrgUnitAsync(
                specificOrgUnitRefId,
                context?.DocumentType,
                includeDelegates,
                cancellationToken).ConfigureAwait(false);
        }

        if (context is null)
        {
            return [];
        }

        WorkerSeatSummaryDto? seat = await LoadSubjectPrimarySeatAsync(
            context.SubjectPersonRefId,
            workflowInstanceId,
            cancellationToken).ConfigureAwait(false);

        if (seat is null)
        {
            return [];
        }

        return scope == OrgUnitApproverScope.SubjectOrgUnit
            ? await ResolveSubjectOrgUnitAsync(seat, context.DocumentType, includeDelegates, cancellationToken)
                .ConfigureAwait(false)
            : await ResolveAncestorOrgUnitAsync(seat, ancestorLevel, context.DocumentType, includeDelegates, cancellationToken)
                .ConfigureAwait(false);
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
}
