namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Endpoints;

public sealed record EndAssignmentBody(
    DateTimeOffset EffectiveToUtc,
    string? Reason = null,
    string? ApprovedByUserId = null);

public sealed record UpdateAssignmentBody(
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc = null,
    decimal FtePercentage = 100m,
    string? WorkLocationTaxBranchRefId = null,
    string? Reason = null);
