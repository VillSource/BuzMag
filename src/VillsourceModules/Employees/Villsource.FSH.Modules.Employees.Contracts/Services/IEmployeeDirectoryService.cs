using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.Employees.Contracts.Services;

/// <summary>
/// Public cross-module service for resolving employees by ReferenceId, EmployeeCode, Identity UserId,
/// and Organizational Position, as well as bridging to Organization Chain-of-Command resolution.
/// </summary>
public interface IEmployeeDirectoryService
{
    Task<EmployeeDirectoryItemDto?> GetByRefIdAsync(
        string employeeRefId,
        CancellationToken cancellationToken = default);

    Task<EmployeeDirectoryItemDto?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<EmployeeDirectoryItemDto?> GetByCodeAsync(
        string legalEntityRefId,
        string employeeCode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PositionIncumbentDto>> GetPositionIncumbentsAsync(
        string positionRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentDto>>> GetEmployeesByPositionRefIdsAsync(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<EmployeeManagerResolutionDto?> ResolveEffectiveManagerAsync(
        string employeeRefId,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<EmployeeManagerResolutionDto?> ResolveEffectiveManagerByUserIdAsync(
        string userId,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeApprovalStepDto>> ResolveApprovalChainAsync(
        string employeeRefId,
        string? documentTypeCode = null,
        int maxDepth = 15,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<EmployeeManagerResolutionDto?> ResolveManagerByApprovalLimitAsync(
        string employeeRefId,
        decimal requiredAmount,
        string currency,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeDirectoryItemDto>> GetDirectReportEmployeesAsync(
        string managerEmployeeRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);
}
