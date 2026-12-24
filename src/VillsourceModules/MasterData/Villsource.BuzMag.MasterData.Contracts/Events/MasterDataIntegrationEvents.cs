using FSH.Framework.Eventing.Abstractions;

namespace Villsource.BuzMag.MasterData.Contracts.Events;

public sealed record BaseCurrencyChangedIntegrationEvent(
    string PreviousBaseCurrencyCode,
    string NewBaseCurrencyCode,
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source) : IIntegrationEvent;

public sealed record TaxCodeRateUpdatedIntegrationEvent(
    string TaxCodeRefId,
    string TaxCode,
    decimal PreviousRate,
    decimal NewRate,
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source) : IIntegrationEvent;

public sealed record DocumentNumberGeneratedIntegrationEvent(
    string DocumentTypeCode,
    string SequenceRuleCode,
    string FormattedNumber,
    long SequenceNumber,
    string PeriodBucketKey,
    string ScopeBucketKey,
    Guid Id,
    DateTime OccurredOnUtc,
    string? TenantId,
    string CorrelationId,
    string Source) : IIntegrationEvent;
