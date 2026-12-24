using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Services.Directory;

namespace Villsource.FSH.Modules.People.Services;

public sealed class PeopleDirectoryService : IPeopleDirectoryService
{
    private readonly PersonDirectoryReader _personReader;
    private readonly PositionIncumbentResolver _incumbentResolver;
    private readonly HumanApprovalBridge _approvalBridge;

    public PeopleDirectoryService(
        PeopleDbContext dbContext,
        IChainOfCommandService chainOfCommandService)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(chainOfCommandService);

        _personReader = new PersonDirectoryReader(dbContext);
        _incumbentResolver = new PositionIncumbentResolver(dbContext);
        _approvalBridge = new HumanApprovalBridge(dbContext, chainOfCommandService, _personReader, _incumbentResolver);
    }

    public Task<PersonDirectoryDto?> GetPersonByRefIdAsync(
        string personRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _personReader.GetPersonByRefIdAsync(personRefId, asOfUtc, cancellationToken);

    public Task<PersonDirectoryDto?> GetPersonByUserIdAsync(
        string userId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _personReader.GetPersonByUserIdAsync(userId, asOfUtc, cancellationToken);

    public Task<WorkerDirectoryDto?> GetWorkerByRefIdAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _personReader.GetWorkerByRefIdAsync(workRelationshipRefId, asOfUtc, cancellationToken);

    public Task<WorkerDirectoryDto?> GetWorkerByCodeAsync(
        string legalEntityRefId,
        string workerCode,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _personReader.GetWorkerByCodeAsync(legalEntityRefId, workerCode, asOfUtc, cancellationToken);

    public Task<IReadOnlyList<PositionIncumbentWorkerDto>> GetPositionIncumbentsAsync(
        string positionRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _incumbentResolver.GetPositionIncumbentsAsync(positionRefId, includeActing, asOfUtc, cancellationToken);

    public Task<IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>>> GetIncumbentsByPositionRefIdsAsync(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _incumbentResolver.GetIncumbentsByPositionRefIdsAsync(positionRefIds, includeActing, asOfUtc, cancellationToken);

    public Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerAsync(
        string requesterPersonRefId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _approvalBridge.ResolveEffectiveManagerAsync(requesterPersonRefId, legalEntityRefId, documentTypeCode, fallbackToOuManager, climbToFirstActive, asOfUtc, cancellationToken);

    public Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerByUserIdAsync(
        string requesterUserId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _approvalBridge.ResolveEffectiveManagerByUserIdAsync(requesterUserId, legalEntityRefId, documentTypeCode, fallbackToOuManager, climbToFirstActive, asOfUtc, cancellationToken);

    public Task<IReadOnlyList<ResolvedHumanApprovalStepDto>> ResolveApprovalChainAsync(
        string requesterPersonRefId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        int maxDepth = 15,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _approvalBridge.ResolveApprovalChainAsync(requesterPersonRefId, legalEntityRefId, documentTypeCode, maxDepth, fallbackToOuManager, asOfUtc, cancellationToken);

    public Task<ResolvedHumanApproverDto?> ResolveApproverByAmountLimitAsync(
        string requesterPersonRefId,
        decimal requiredAmount,
        string currency,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _approvalBridge.ResolveApproverByAmountLimitAsync(requesterPersonRefId, requiredAmount, currency, legalEntityRefId, documentTypeCode, fallbackToOuManager, asOfUtc, cancellationToken);

    public Task<ResolvedHumanApproverDto?> ResolveApproverByMinJobGradeAsync(
        string requesterPersonRefId,
        int? minRankOrder = null,
        string? minJobLevelCategory = null,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _approvalBridge.ResolveApproverByMinJobGradeAsync(requesterPersonRefId, minRankOrder, minJobLevelCategory, legalEntityRefId, documentTypeCode, fallbackToOuManager, asOfUtc, cancellationToken);

    public Task<IReadOnlyList<WorkerDirectoryDto>> GetDirectReportWorkersAsync(
        string managerPersonRefId,
        string? legalEntityRefId = null,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default) =>
        _approvalBridge.GetDirectReportWorkersAsync(managerPersonRefId, legalEntityRefId, includeActing, asOfUtc, cancellationToken);
}
