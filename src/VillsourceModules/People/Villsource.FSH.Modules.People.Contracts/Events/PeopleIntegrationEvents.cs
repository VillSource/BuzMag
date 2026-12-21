using FSH.Framework.Eventing.Abstractions;

namespace Villsource.FSH.Modules.People.Contracts.Events;

public sealed record PersonCreatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid PersonId,
    string PersonRefId,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail,
    string? UserId) : IIntegrationEvent;

public sealed record PersonUpdatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid PersonId,
    string PersonRefId,
    string FullName,
    string InternationalFullName,
    string PrimaryWorkEmail) : IIntegrationEvent;

public sealed record PersonUserBoundIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid PersonId,
    string PersonRefId,
    string UserId) : IIntegrationEvent;

public sealed record PersonUserUnboundIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid PersonId,
    string PersonRefId,
    string PreviousUserId) : IIntegrationEvent;

public sealed record WorkerHiredIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string Status,
    DateTimeOffset EffectiveDateUtc) : IIntegrationEvent;

public sealed record WorkerStatusChangedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string PreviousStatus,
    string NewStatus,
    DateTimeOffset EffectiveDateUtc) : IIntegrationEvent;

public sealed record WorkerTerminatedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string? UserId,
    string LegalEntityRefId,
    string WorkerCode,
    DateTimeOffset TerminationDateUtc,
    string TerminationCategory,
    string? Reason) : IIntegrationEvent;

public sealed record WorkerPositionAssignedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid PositionAssignmentId,
    string PositionAssignmentRefId,
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc) : IIntegrationEvent;

public sealed record WorkerPositionEndedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid PositionAssignmentId,
    string PositionAssignmentRefId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string PositionRefId,
    DateTimeOffset EffectiveToUtc) : IIntegrationEvent;

public sealed record WorkerCostAllocationChangedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source,
    Guid ScheduleId,
    string ScheduleRefId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc) : IIntegrationEvent;
