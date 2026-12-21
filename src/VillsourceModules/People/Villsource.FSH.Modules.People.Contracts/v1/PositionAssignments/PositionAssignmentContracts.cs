using Mediator;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public sealed record PositionAssignmentDto(
    string ReferenceId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    string OrgUnitRefId,
    string PositionRefId,
    string PositionCode,
    string PositionTitle,
    string? DefaultCostCenterRefId,
    string? WorkLocationTaxBranchRefId,
    string AssignmentType,
    bool IsPrimary,
    bool ConsumesHeadcount,
    decimal FtePercentage,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    bool IsEffectiveAtEvaluatedTime,
    string? Reason,
    Guid? SourceTransactionId);

// ── Commands ──────────────────────────────────────────────────────────────────

public sealed record AssignWorkerPositionCommand(
    string WorkRelationshipRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc = null,
    decimal FtePercentage = 100m,
    string? WorkLocationTaxBranchRefId = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

/// <summary>
/// Atomically executes a primary seat Transfer or Promotion: closes the worker's currently open
/// primary PositionAssignment at EffectiveDateUtc and opens the new primary seat at EffectiveDateUtc.
/// </summary>
public sealed record TransferWorkerPrimaryPositionCommand(
    string WorkRelationshipRefId,
    string NewPositionRefId,
    DateTimeOffset EffectiveDateUtc,
    bool IsPromotion = false,
    decimal FtePercentage = 100m,
    string? WorkLocationTaxBranchRefId = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record UpdatePositionAssignmentCommand(
    string AssignmentRefId,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc = null,
    decimal FtePercentage = 100m,
    string? WorkLocationTaxBranchRefId = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

public sealed record EndPositionAssignmentCommand(
    string AssignmentRefId,
    DateTimeOffset EffectiveToUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

// ── Queries ───────────────────────────────────────────────────────────────────

public sealed record GetWorkerPositionAssignmentsQuery(
    string WorkRelationshipRefId,
    bool ActiveOnlyAtAsOf = false,
    DateTimeOffset? AsOfUtc = null) : IRequest<IReadOnlyList<PositionAssignmentDto>>;

public sealed record GetPositionIncumbentsQuery(
    string PositionRefId,
    bool IncludeActing = false,
    DateTimeOffset? AsOfUtc = null) : IRequest<IReadOnlyList<PositionIncumbentWorkerDto>>;
