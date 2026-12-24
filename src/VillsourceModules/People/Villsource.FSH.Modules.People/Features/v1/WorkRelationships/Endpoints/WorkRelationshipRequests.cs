using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Endpoints;

public sealed record EffectiveTransitionBody(
    DateTimeOffset EffectiveDateUtc,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null);

public sealed record ExtendProbationBody(
    DateTimeOffset NewProbationEndDateUtc,
    string? Reason = null,
    string? ApprovedByUserId = null);

public sealed record RehireBody(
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
    string? ApprovedByUserId = null);

public sealed record UpdateTermsBody(
    string EngagementCategory,
    DateTimeOffset EffectiveDateUtc,
    DateTimeOffset? ExpectedEndDateUtc = null,
    int? NoticePeriodDays = null,
    string? AgencyVendorRefId = null,
    bool? IsPrimaryRelationship = null,
    string? Reason = null);

public sealed record TerminateBody(
    DateTimeOffset TerminationDateUtc,
    string TerminationCategory,
    string? Reason = null,
    bool IsEligibleForRehire = true,
    string? SourceChannel = null,
    string? SourceDocumentRef = null,
    string? ApprovedByUserId = null);
