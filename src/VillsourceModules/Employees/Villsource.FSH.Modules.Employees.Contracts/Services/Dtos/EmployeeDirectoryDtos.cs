using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;

/// <summary>
/// Directory-safe projection of an employee with their primary organizational position snapshot.
/// Suitable for cross-module lookups, workflow routing, and employee directories without exposing sensitive PII.
/// </summary>
public sealed record EmployeeDirectoryItemDto(
    string RefId,
    string EmployeeCode,
    string LegalEntityRefId,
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
    string Status,
    string EmploymentType,
    bool IsActive,
    string? PrimaryPositionRefId,
    string? PrimaryPositionCode,
    string? PrimaryPositionTitle,
    string? PrimaryOrgUnitRefId);

/// <summary>
/// Represents an employee occupying a specific position at a point in time.
/// </summary>
public sealed record PositionIncumbentDto(
    string EmploymentRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    decimal FtePercentage,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    EmployeeDirectoryItemDto Employee);

/// <summary>
/// Represents a resolved manager or approver along with the concrete employees currently occupying the effective position.
/// </summary>
public sealed record EmployeeManagerResolutionDto(
    ManagerResolutionSource ResolutionSource,
    bool IsDelegated,
    ChainOfCommandPositionDto NominalPosition,
    ChainOfCommandPositionDto EffectiveManagerPosition,
    IReadOnlyList<EmployeeDirectoryItemDto> EffectiveManagerEmployees,
    string? DelegationRefId = null,
    string? DelegationTypeKey = null);

/// <summary>
/// Represents a single step in an employee's upward approval chain, resolving each approver position
/// to the concrete employee(s) and user ID(s) who can act on the step.
/// </summary>
public sealed record EmployeeApprovalStepDto(
    int StepOrder,
    ManagerResolutionSource ResolutionSource,
    bool IsDelegated,
    ChainOfCommandPositionDto NominalPosition,
    ChainOfCommandPositionDto EffectiveApproverPosition,
    IReadOnlyList<EmployeeDirectoryItemDto> EffectiveApproverEmployees,
    string? DelegationRefId = null,
    string? DelegationTypeKey = null);
