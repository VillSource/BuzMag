using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Contracts.Services;

public interface IApproverResolverService
{
    Task<IReadOnlyList<ApproverTargetDto>> ResolveDirectAsync(
        DirectApproverKind kind,
        IReadOnlyCollection<string> targetIds,
        bool includeActing = true,
        string? documentTypeCode = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApproverTargetDto>> ResolveDocumentActorAsync(
        string workflowInstanceId,
        ApprovalSubjectKind actorRole,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApproverTargetDto>> ResolveManagerAsync(
        string workflowInstanceId,
        ManagerApproverKind managerKind,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        bool fallbackToOrgUnit = true,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApproverTargetDto>> ResolveOrgUnitAsync(
        string workflowInstanceId,
        OrgUnitApproverScope scope,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        string? specificOrgUnitRefId = null,
        int ancestorLevel = 1,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApproverTargetDto>> ResolveReportingChainAsync(
        string workflowInstanceId,
        ReportingChainMode mode,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        int? minRankOrder = null,
        string? minLevelCategory = null,
        int maxDepth = 10,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApproverTargetDto>> ResolveByAuthorityLimitAsync(
        string workflowInstanceId,
        decimal requiredAmount,
        string currency,
        ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
        bool includeDelegates = true,
        CancellationToken cancellationToken = default);

    IReadOnlyList<ApproverTargetDto> MergeAndDeduplicate(
        IEnumerable<ApproverTargetDto>? existing,
        IEnumerable<ApproverTargetDto>? additional);
}
