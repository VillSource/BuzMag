namespace Villsource.BuzMag.Approval.Contracts.Dtos;

public sealed record ApproverTargetDto(
    string UserId,
    string? PersonRefId,
    string DisplayName,
    string ResolvedByRule,
    string? DelegatedFromPersonRefId = null,
    string? DelegatedFromName = null);
