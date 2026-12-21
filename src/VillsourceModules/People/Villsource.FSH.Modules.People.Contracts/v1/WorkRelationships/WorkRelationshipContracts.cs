using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;

namespace Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public sealed record WorkRelationshipPeriodDto(
    string ReferenceId,
    string Status,
    string EngagementCategory,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string? ReasonCode,
    Guid? SourceTransactionId);

public sealed record WorkRelationshipSummaryDto(
    string ReferenceId,
    string PersonRefId,
    string? UserId,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string StatusAsOf,
    string CurrentStatus,
    bool IsPrimaryRelationship,
    bool IsActive,
    DateTimeOffset HireDate,
    DateTimeOffset? ProbationEndDate,
    DateTimeOffset? ExpectedEndDate,
    DateTimeOffset? TerminationDate,
    string? PrimaryPositionRefId,
    string? PrimaryPositionCode,
    string? PrimaryPositionTitle,
    string? PrimaryOrgUnitRefId);

public sealed record WorkRelationshipDetailDto(
    string ReferenceId,
    string PersonRefId,
    string? UserId,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string? AgencyVendorRefId,
    string StatusAsOf,
    string CurrentStatus,
    bool IsPrimaryRelationship,
    bool IsActive,
    DateTimeOffset OriginalHireDate,
    DateTimeOffset HireDate,
    DateTimeOffset? ProbationEndDate,
    DateTimeOffset? ExpectedEndDate,
    DateTimeOffset? TerminationDate,
    string? TerminationCategory,
    string? TerminationReason,
    int? NoticePeriodDays,
    bool? IsEligibleForRehire,
    DateTimeOffset EvaluatedAsOfUtc,
    IReadOnlyList<WorkRelationshipPeriodDto> StatusPeriods,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);

// ── Commands ──────────────────────────────────────────────────────────────────

public sealed record InitialPositionSeedInput(
    string PositionRefId,
    decimal FtePercentage = 100m,
    string? WorkLocationTaxBranchRefId = null,
    string? Reason = null);

public sealed record HireWorkerCommand(
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    DateTimeOffset HireDateUtc,
    bool HasProbation = false,
    DateTimeOffset? ProbationEndDateUtc = null,
    DateTimeOffset? ExpectedEndDateUtc = null,
    int? NoticePeriodDays = null,
    string? AgencyVendorRefId = null,
    bool IsPrimaryRelationship = true,
    InitialPositionSeedInput? InitialPrimaryPosition = null,
    IReadOnlyList<CostAllocationLineInput>? InitialCostAllocations = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record RehireWorkerCommand(
    string WorkRelationshipRefId,
    string EngagementCategory,
    DateTimeOffset RehireDateUtc,
    bool HasProbation = false,
    DateTimeOffset? ProbationEndDateUtc = null,
    DateTimeOffset? ExpectedEndDateUtc = null,
    int? NoticePeriodDays = null,
    InitialPositionSeedInput? InitialPrimaryPosition = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record ConfirmProbationCommand(
    string WorkRelationshipRefId,
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record ExtendProbationCommand(
    string WorkRelationshipRefId,
    DateTimeOffset NewProbationEndDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record UpdateWorkRelationshipTermsCommand(
    string WorkRelationshipRefId,
    string EngagementCategory,
    DateTimeOffset EffectiveDateUtc,
    DateTimeOffset? ExpectedEndDateUtc = null,
    int? NoticePeriodDays = null,
    string? AgencyVendorRefId = null,
    bool? IsPrimaryRelationship = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

public sealed record StartLeaveOfAbsenceCommand(
    string WorkRelationshipRefId,
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record ReturnFromLeaveCommand(
    string WorkRelationshipRefId,
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record SuspendWorkerCommand(
    string WorkRelationshipRefId,
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record ReinstateWorkerCommand(
    string WorkRelationshipRefId,
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record TerminateWorkerCommand(
    string WorkRelationshipRefId,
    DateTimeOffset TerminationDateUtc,
    string TerminationCategory,
    string? Reason = null,
    bool IsEligibleForRehire = true,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record CancelPreHireCommand(
    string WorkRelationshipRefId,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

// ── Queries ───────────────────────────────────────────────────────────────────

public sealed record GetWorkRelationshipByRefIdQuery(
    string WorkRelationshipRefId,
    DateTimeOffset? AsOfUtc = null) : IRequest<WorkRelationshipDetailDto>;

public sealed record GetWorkRelationshipsByPersonQuery(
    string PersonRefId,
    DateTimeOffset? AsOfUtc = null) : IRequest<IReadOnlyList<WorkRelationshipSummaryDto>>;

public sealed record SearchWorkRelationshipsQuery : IPagedQuery, IRequest<PagedResponse<WorkRelationshipSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? OrgUnitRefId { get; set; }
    public string? PositionRefId { get; set; }
    public string? WorkerType { get; set; }
    public string? EngagementCategory { get; set; }
    public string? Status { get; set; }
    public bool? IsActive { get; set; }
    public DateTimeOffset? AsOfUtc { get; set; }
}
