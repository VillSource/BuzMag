namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Dtos;

public sealed record EmployeePrimaryPositionDto(
    string EmploymentRefId,
    string PositionRefId,
    string PositionCode,
    string PositionTitle,
    string LegalEntityRefId,
    string OrgUnitRefId,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo);

public sealed record EmployeeEmploymentBriefDto(
    string RefId,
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
    bool IsActive);

public sealed record EmployeeSummaryDto(
    string RefId,
    string LegalEntityRefId,
    string EmployeeCode,
    string? UserId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    string? Nickname,
    string WorkEmail,
    string? WorkPhone,
    string? AvatarUrl,
    string EmploymentType,
    string Status,
    DateTimeOffset HireDate,
    bool IsActive,
    EmployeePrimaryPositionDto? PrimaryPosition);

public sealed record EmployeeLookupDto(
    string RefId,
    string LegalEntityRefId,
    string EmployeeCode,
    string? UserId,
    string FirstName,
    string LastName,
    string InternationalFirstName,
    string InternationalLastName,
    string? Nickname,
    string WorkEmail,
    string? AvatarUrl,
    string? PrimaryPositionRefId,
    string? PrimaryPositionTitle,
    string? PrimaryOrgUnitRefId,
    string Status,
    bool IsActive);
