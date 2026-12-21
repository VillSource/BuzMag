using Mediator;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;

// ── DTOs & Inputs ─────────────────────────────────────────────────────────────

public sealed record CostAllocationLineInput(
    string CostCenterRefId,
    decimal Percentage);

public sealed record CostAllocationLineDto(
    string CostCenterRefId,
    string CostCenterCode,
    decimal Percentage);

public sealed record CostAllocationScheduleDto(
    string ReferenceId,
    string WorkRelationshipRefId,
    string PersonRefId,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    bool IsEffectiveAtEvaluatedTime,
    string? Reason,
    Guid? SourceTransactionId,
    IReadOnlyList<CostAllocationLineDto> Lines);

// ── Commands ──────────────────────────────────────────────────────────────────

public sealed record ScheduleWorkerCostAllocationCommand(
    string WorkRelationshipRefId,
    DateTimeOffset EffectiveFromUtc,
    IReadOnlyList<CostAllocationLineInput> Lines,
    DateTimeOffset? EffectiveToUtc = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null) : IRequest<string>;

public sealed record EndWorkerCostAllocationScheduleCommand(
    string ScheduleRefId,
    DateTimeOffset EffectiveToUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

// ── Queries ───────────────────────────────────────────────────────────────────

public sealed record GetWorkerCostAllocationHistoryQuery(
    string WorkRelationshipRefId,
    DateTimeOffset? AsOfUtc = null) : IRequest<IReadOnlyList<CostAllocationScheduleDto>>;

public sealed record ResolveEffectiveWorkerCostingQuery(
    string WorkRelationshipRefId,
    DateTimeOffset? AsOfUtc = null) : IRequest<WorkerEffectiveCostingDto>;
