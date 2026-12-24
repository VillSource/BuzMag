namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Endpoints;

public sealed record EndCostScheduleBody(DateTimeOffset EffectiveToUtc, string? Reason = null);
