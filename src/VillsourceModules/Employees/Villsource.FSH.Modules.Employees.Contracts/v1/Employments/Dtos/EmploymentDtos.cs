using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Dtos;

public sealed record EmploymentSummaryDto(
    string RefId,
    string EmployeeRefId,
    string EmployeeCode,
    string EmployeeFullName,
    string EmployeeInternationalFullName,
    string? UserId,
    string PositionRefId,
    string PositionCode,
    string PositionTitle,
    string LegalEntityRefId,
    string OrgUnitRefId,
    string AssignmentType,
    bool IsPrimary,
    decimal FtePercentage,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    bool IsActive,
    string? ActiveContractRefId,
    string? ActiveContractNumber);

public sealed record EmploymentDetailDto(
    string RefId,
    string EmployeeRefId,
    string EmployeeCode,
    string EmployeeFullName,
    string EmployeeInternationalFullName,
    string? UserId,
    string PositionRefId,
    string PositionCode,
    string PositionTitle,
    string LegalEntityRefId,
    string OrgUnitRefId,
    string AssignmentType,
    bool IsPrimary,
    decimal FtePercentage,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string? Reason,
    bool IsActive,
    ContractBriefDto? ActiveContract,
    IReadOnlyList<ContractBriefDto> Contracts,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);
