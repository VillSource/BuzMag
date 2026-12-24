using FSH.Framework.Core.Domain;

namespace Villsource.FSH.Modules.People.Domain.CostAllocations;

public sealed record WorkerCostAllocationScheduledDomainEvent(
    Guid ScheduleId,
    string ScheduleRefId,
    string WorkRelationshipRefId,
    string PersonRefId,
    string LegalEntityRefId,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
