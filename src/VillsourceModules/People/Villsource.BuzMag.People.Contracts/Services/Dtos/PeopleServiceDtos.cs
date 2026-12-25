using Villsource.BuzMag.Organization.Contracts.Services.Dtos;

namespace Villsource.BuzMag.People.Contracts.Services.Dtos;

public sealed record PersonDirectoryDto(
    string PersonRefId,
    string? UserId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string FullName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    string InternationalFullName,
    string? Nickname,
    string PrimaryWorkEmail,
    string? WorkPhone,
    string? MobilePhone,
    string? AvatarFileRefId,
    bool IsActive,
    WorkerSeatSummaryDto? PrimarySeat,
    IReadOnlyList<WorkerRelationshipSummaryDto> ActiveWorkRelationships);

public sealed record WorkerRelationshipSummaryDto(
    string WorkRelationshipRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string Status,
    bool IsPrimaryRelationship,
    DateTimeOffset HireDate,
    WorkerSeatSummaryDto? PrimarySeat);

public sealed record WorkerSeatSummaryDto(
    string PositionAssignmentRefId,
    string LegalEntityRefId,
    string OrgUnitRefId,
    string PositionRefId,
    string PositionCode,
    string PositionTitle,
    string? DefaultCostCenterRefId,
    string? WorkLocationTaxBranchRefId,
    string AssignmentType,
    bool IsPrimary,
    decimal FtePercentage,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo);

public sealed record WorkerDirectoryDto(
    string WorkRelationshipRefId,
    string PersonRefId,
    string? UserId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string Status,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail,
    string? WorkPhone,
    bool IsActive,
    WorkerSeatSummaryDto? PrimarySeat);

public sealed record PositionIncumbentWorkerDto(
    string PositionAssignmentRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    bool ConsumesHeadcount,
    decimal FtePercentage,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    WorkerDirectoryDto Worker);

public sealed record ResolvedHumanApproverDto(
    string RequesterPositionRefId,
    ChainOfCommandPositionDto NominalManagerPosition,
    ChainOfCommandPositionDto EffectiveApproverPosition,
    ManagerResolutionSource ResolutionSource,
    bool IsDelegated,
    ResolvedDelegationDto? AppliedDelegation,
    IReadOnlyList<WorkerDirectoryDto> EffectiveApproverWorkers,
    WorkerDirectoryDto? PrimaryApproverWorker);

public sealed record ResolvedHumanApprovalStepDto(
    int StepOrder,
    ResolvedHumanApproverDto Resolution);

public sealed record EffectiveCostAllocationLineDto(
    string CostCenterRefId,
    string? CostCenterCode,
    decimal Percentage);

public sealed record WorkerEffectiveCostingDto(
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    DateTimeOffset AsOfUtc,
    bool IsFromCustomSchedule,
    string? SourceScheduleRefId,
    string? FallbackPositionRefId,
    IReadOnlyList<EffectiveCostAllocationLineDto> Allocations);

public sealed record WorkerScheduleContextDto(
    string WorkRelationshipRefId,
    string PersonRefId,
    string? UserId,
    string WorkerCode,
    string FullName,
    string InternationalFullName,
    string LegalEntityRefId,
    string? WorkLocationTaxBranchRefId,
    string? OrgUnitRefId,
    string? PositionRefId,
    DateTimeOffset HireDate,
    bool IsActive);
