using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.People.Contracts.Services;

/// <summary>
/// Public cross-module ERP directory service for resolving workforce people, per-company work relationships,
/// effective-dated seat incumbents, and human-level Chain-of-Command approval routing.
/// </summary>
public interface IPeopleDirectoryService
{
    Task<PersonDirectoryDto?> GetPersonByRefIdAsync(
        string personRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<PersonDirectoryDto?> GetPersonByUserIdAsync(
        string userId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<WorkerDirectoryDto?> GetWorkerByRefIdAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<WorkerScheduleContextDto?> GetWorkerScheduleContextByRefIdAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<WorkerDirectoryDto?> GetWorkerByCodeAsync(
        string legalEntityRefId,
        string workerCode,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PositionIncumbentWorkerDto>> GetPositionIncumbentsAsync(
        string positionRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>>> GetIncumbentsByPositionRefIdsAsync(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerAsync(
        string requesterPersonRefId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerByUserIdAsync(
        string requesterUserId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResolvedHumanApprovalStepDto>> ResolveApprovalChainAsync(
        string requesterPersonRefId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        int maxDepth = 15,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<ResolvedHumanApproverDto?> ResolveApproverByAmountLimitAsync(
        string requesterPersonRefId,
        decimal requiredAmount,
        string currency,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<ResolvedHumanApproverDto?> ResolveApproverByMinJobGradeAsync(
        string requesterPersonRefId,
        int? minRankOrder = null,
        string? minJobLevelCategory = null,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkerDirectoryDto>> GetDirectReportWorkersAsync(
        string managerPersonRefId,
        string? legalEntityRefId = null,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);
}
