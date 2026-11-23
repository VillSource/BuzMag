using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.Services;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Mappers;
using Villsource.FSH.Modules.Organization.Contracts.Services;

namespace Villsource.FSH.Modules.Employees.Services;

public sealed class EmployeeDirectoryService(
    EmployeesDbContext dbContext,
    IChainOfCommandService chainOfCommandService) : IEmployeeDirectoryService
{
    public async Task<EmployeeDirectoryItemDto?> GetByRefIdAsync(
        string employeeRefId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeRefId);
        var normalized = employeeRefId.Trim();

        var entity = await dbContext.Employees
            .AsNoTracking()
            .Include(e => e.Employments)
            .FirstOrDefaultAsync(e => e.ReferenceId == normalized, cancellationToken)
            .ConfigureAwait(false);

        return entity?.ToDirectoryItemDto();
    }

    public async Task<EmployeeDirectoryItemDto?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var normalized = userId.Trim();

        var entity = await dbContext.Employees
            .AsNoTracking()
            .Include(e => e.Employments)
            .FirstOrDefaultAsync(e => e.UserId == normalized, cancellationToken)
            .ConfigureAwait(false);

        return entity?.ToDirectoryItemDto();
    }

    public async Task<EmployeeDirectoryItemDto?> GetByCodeAsync(
        string legalEntityRefId,
        string employeeCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeCode);

        var normalizedLe = legalEntityRefId.Trim();
        var normalizedCode = employeeCode.Trim().ToUpperInvariant();

        var entity = await dbContext.Employees
            .AsNoTracking()
            .Include(e => e.Employments)
            .FirstOrDefaultAsync(
                e => e.LegalEntityRefId == normalizedLe && e.EmployeeCode == normalizedCode,
                cancellationToken)
            .ConfigureAwait(false);

        return entity?.ToDirectoryItemDto();
    }

    public async Task<IReadOnlyList<PositionIncumbentDto>> GetPositionIncumbentsAsync(
        string positionRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(positionRefId);
        var normalized = positionRefId.Trim();

        var map = await GetEmployeesByPositionRefIdsAsync(
                [normalized],
                includeActing,
                asOfUtc,
                cancellationToken)
            .ConfigureAwait(false);

        return map.TryGetValue(normalized, out var list) ? list : [];
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentDto>>> GetEmployeesByPositionRefIdsAsync(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(positionRefIds);

        var refs = positionRefIds
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (refs.Length == 0)
        {
            return new Dictionary<string, IReadOnlyList<PositionIncumbentDto>>(StringComparer.Ordinal);
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var actingKey = EmploymentAssignmentType.Acting.Key;

        var rows = await dbContext.Employments
            .AsNoTracking()
            .Where(a =>
                refs.Contains(a.PositionRefId) &&
                a.IsActive &&
                (includeActing || a.AssignmentType != actingKey) &&
                a.EffectiveFrom <= utc &&
                (a.EffectiveTo == null || a.EffectiveTo >= utc) &&
                a.Employee != null &&
                !a.Employee.IsDeleted &&
                a.Employee.IsActive)
            .OrderByDescending(a => a.IsPrimary)
            .ThenBy(a => a.EffectiveFrom)
            .Select(a => new
            {
                a.ReferenceId,
                a.PositionRefId,
                a.AssignmentType,
                a.IsPrimary,
                a.FtePercentage,
                a.EffectiveFrom,
                a.EffectiveTo,
                EmpRefId = a.Employee!.ReferenceId,
                a.Employee.EmployeeCode,
                EmpLegalEntityRefId = a.Employee.LegalEntityRefId,
                a.Employee.UserId,
                a.Employee.Title,
                a.Employee.FirstName,
                a.Employee.MiddleName,
                a.Employee.LastName,
                a.Employee.InternationalTitle,
                a.Employee.InternationalFirstName,
                a.Employee.InternationalMiddleName,
                a.Employee.InternationalLastName,
                a.Employee.Nickname,
                a.Employee.WorkEmail,
                a.Employee.WorkPhone,
                a.Employee.AvatarUrl,
                a.Employee.Status,
                a.Employee.EmploymentType,
                EmpIsActive = a.Employee.IsActive,
                Primary = a.Employee.Employments
                    .Where(p => !p.IsDeleted && p.IsActive && p.IsPrimary)
                    .OrderByDescending(p => p.EffectiveFrom)
                    .Select(p => new
                    {
                        p.PositionRefId,
                        p.PositionCode,
                        p.PositionTitle,
                        p.OrgUnitRefId
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var result = new Dictionary<string, IReadOnlyList<PositionIncumbentDto>>(StringComparer.Ordinal);
        foreach (var group in rows.GroupBy(r => r.PositionRefId, StringComparer.Ordinal))
        {
            result[group.Key] = group
                .Select(r => new PositionIncumbentDto(
                    EmploymentRefId: r.ReferenceId,
                    PositionRefId: r.PositionRefId,
                    AssignmentType: r.AssignmentType,
                    IsPrimary: r.IsPrimary,
                    FtePercentage: r.FtePercentage,
                    EffectiveFrom: r.EffectiveFrom,
                    EffectiveTo: r.EffectiveTo,
                    Employee: new EmployeeDirectoryItemDto(
                        RefId: r.EmpRefId,
                        EmployeeCode: r.EmployeeCode,
                        LegalEntityRefId: r.EmpLegalEntityRefId,
                        UserId: r.UserId,
                        Title: r.Title,
                        FirstName: r.FirstName,
                        MiddleName: r.MiddleName,
                        LastName: r.LastName,
                        InternationalTitle: r.InternationalTitle,
                        InternationalFirstName: r.InternationalFirstName,
                        InternationalMiddleName: r.InternationalMiddleName,
                        InternationalLastName: r.InternationalLastName,
                        Nickname: r.Nickname,
                        WorkEmail: r.WorkEmail,
                        WorkPhone: r.WorkPhone,
                        AvatarUrl: r.AvatarUrl,
                        Status: r.Status,
                        EmploymentType: r.EmploymentType,
                        IsActive: r.EmpIsActive,
                        PrimaryPositionRefId: r.Primary?.PositionRefId,
                        PrimaryPositionCode: r.Primary?.PositionCode,
                        PrimaryPositionTitle: r.Primary?.PositionTitle,
                        PrimaryOrgUnitRefId: r.Primary?.OrgUnitRefId)))
                .ToList();
        }

        return result;
    }

    public async Task<EmployeeManagerResolutionDto?> ResolveEffectiveManagerAsync(
        string employeeRefId,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeRefId);

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var primaryPositionRefId = await ResolveEmployeePositionRefIdAsync(employeeRefId.Trim(), utc, cancellationToken)
            .ConfigureAwait(false);

        if (primaryPositionRefId is null)
        {
            return null;
        }

        var resolution = await chainOfCommandService
            .ResolveEffectiveManagerAsync(
                primaryPositionRefId,
                documentTypeCode,
                fallbackToOuManager,
                climbToFirstActive,
                utc,
                cancellationToken)
            .ConfigureAwait(false);

        if (resolution is null)
        {
            return null;
        }

        var occupants = await GetPositionIncumbentsAsync(
                resolution.EffectiveApproverPosition.RefId,
                includeActing: true,
                utc,
                cancellationToken)
            .ConfigureAwait(false);

        return new EmployeeManagerResolutionDto(
            ResolutionSource: resolution.ResolutionSource,
            IsDelegated: resolution.IsDelegated,
            NominalPosition: resolution.NominalManagerPosition,
            EffectiveManagerPosition: resolution.EffectiveApproverPosition,
            EffectiveManagerEmployees: occupants.Select(o => o.Employee).ToList(),
            DelegationRefId: resolution.ActiveDelegation?.DelegationRefId,
            DelegationTypeKey: resolution.ActiveDelegation?.DelegationTypeKey);
    }

    public async Task<EmployeeManagerResolutionDto?> ResolveEffectiveManagerByUserIdAsync(
        string userId,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var normalized = userId.Trim();

        var employeeRefId = await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.UserId == normalized)
            .Select(e => e.ReferenceId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"No employee is linked to user '{normalized}'.");

        return await ResolveEffectiveManagerAsync(
                employeeRefId,
                documentTypeCode,
                fallbackToOuManager,
                climbToFirstActive,
                asOfUtc,
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<EmployeeApprovalStepDto>> ResolveApprovalChainAsync(
        string employeeRefId,
        string? documentTypeCode = null,
        int maxDepth = 15,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeRefId);

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var primaryPositionRefId = await ResolveEmployeePositionRefIdAsync(employeeRefId.Trim(), utc, cancellationToken)
            .ConfigureAwait(false);

        if (primaryPositionRefId is null)
        {
            return [];
        }

        var chain = await chainOfCommandService
            .ResolveApprovalChainAsync(
                primaryPositionRefId,
                documentTypeCode,
                maxDepth,
                fallbackToOuManager,
                utc,
                cancellationToken)
            .ConfigureAwait(false);

        if (chain.Count == 0)
        {
            return [];
        }

        var positionRefs = chain.Select(s => s.EffectiveApproverPosition.RefId).Distinct(StringComparer.Ordinal).ToArray();
        var occupantsMap = await GetEmployeesByPositionRefIdsAsync(positionRefs, includeActing: true, utc, cancellationToken)
            .ConfigureAwait(false);

        return chain.Select(step =>
        {
            var employees = occupantsMap.TryGetValue(step.EffectiveApproverPosition.RefId, out var list)
                ? list.Select(i => i.Employee).ToList()
                : [];

            return new EmployeeApprovalStepDto(
                StepOrder: step.StepOrder,
                ResolutionSource: step.ResolutionSource,
                IsDelegated: step.IsDelegated,
                NominalPosition: step.NominalManagerPosition,
                EffectiveApproverPosition: step.EffectiveApproverPosition,
                EffectiveApproverEmployees: employees,
                DelegationRefId: step.ActiveDelegation?.DelegationRefId,
                DelegationTypeKey: step.ActiveDelegation?.DelegationTypeKey);
        }).ToList();
    }

    public async Task<EmployeeManagerResolutionDto?> ResolveManagerByApprovalLimitAsync(
        string employeeRefId,
        decimal requiredAmount,
        string currency,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeRefId);

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var primaryPositionRefId = await ResolveEmployeePositionRefIdAsync(employeeRefId.Trim(), utc, cancellationToken)
            .ConfigureAwait(false);

        if (primaryPositionRefId is null)
        {
            return null;
        }

        var resolution = await chainOfCommandService
            .ResolveManagerByApprovalLimitAsync(
                primaryPositionRefId,
                requiredAmount,
                currency,
                documentTypeCode,
                fallbackToOuManager,
                utc,
                cancellationToken)
            .ConfigureAwait(false);

        if (resolution is null)
        {
            return null;
        }

        var occupants = await GetPositionIncumbentsAsync(
                resolution.EffectiveApproverPosition.RefId,
                includeActing: true,
                utc,
                cancellationToken)
            .ConfigureAwait(false);

        return new EmployeeManagerResolutionDto(
            ResolutionSource: resolution.ResolutionSource,
            IsDelegated: resolution.IsDelegated,
            NominalPosition: resolution.NominalManagerPosition,
            EffectiveManagerPosition: resolution.EffectiveApproverPosition,
            EffectiveManagerEmployees: occupants.Select(o => o.Employee).ToList(),
            DelegationRefId: resolution.ActiveDelegation?.DelegationRefId,
            DelegationTypeKey: resolution.ActiveDelegation?.DelegationTypeKey);
    }

    public async Task<IReadOnlyList<EmployeeDirectoryItemDto>> GetDirectReportEmployeesAsync(
        string managerEmployeeRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(managerEmployeeRefId);
        var normalized = managerEmployeeRefId.Trim();
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var employee = await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.ReferenceId == normalized)
            .Select(e => new
            {
                e.Id,
                PositionRefs = e.Employments
                    .Where(a => !a.IsDeleted && a.IsActive && a.EffectiveFrom <= utc && (a.EffectiveTo == null || a.EffectiveTo >= utc))
                    .Select(a => a.PositionRefId)
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Employee '{normalized}' was not found.");

        if (employee.PositionRefs.Count == 0)
        {
            return [];
        }

        var subordinatePositionRefs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var managerPosRef in employee.PositionRefs.Distinct(StringComparer.Ordinal))
        {
            var reports = await chainOfCommandService
                .GetDirectReportsAsync(managerPosRef, includeInactive: false, utc, cancellationToken)
                .ConfigureAwait(false);

            foreach (var report in reports)
            {
                subordinatePositionRefs.Add(report.RefId);
            }
        }

        if (subordinatePositionRefs.Count == 0)
        {
            return [];
        }

        var occupantsByPos = await GetEmployeesByPositionRefIdsAsync(
                subordinatePositionRefs,
                includeActing,
                utc,
                cancellationToken)
            .ConfigureAwait(false);

        return occupantsByPos.Values
            .SelectMany(list => list)
            .Select(i => i.Employee)
            .Where(e => !string.Equals(e.RefId, normalized, StringComparison.Ordinal))
            .GroupBy(e => e.RefId, StringComparer.Ordinal)
            .Select(g => g.First())
            .OrderBy(e => e.EmployeeCode, StringComparer.Ordinal)
            .ToList();
    }

    private async Task<string?> ResolveEmployeePositionRefIdAsync(
        string employeeRefId,
        DateTimeOffset utc,
        CancellationToken cancellationToken)
    {
        var employee = await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.ReferenceId == employeeRefId)
            .Select(e => new
            {
                e.Id,
                PositionRefId = e.Employments
                    .Where(a => !a.IsDeleted && a.IsActive && a.EffectiveFrom <= utc && (a.EffectiveTo == null || a.EffectiveTo >= utc))
                    .OrderByDescending(a => a.IsPrimary)
                    .ThenByDescending(a => a.EffectiveFrom)
                    .Select(a => a.PositionRefId)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Employee '{employeeRefId}' was not found.");

        return employee.PositionRefId;
    }
}
