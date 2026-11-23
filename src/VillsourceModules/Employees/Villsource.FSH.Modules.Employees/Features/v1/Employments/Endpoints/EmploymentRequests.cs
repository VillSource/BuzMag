namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Endpoints;

internal sealed record AssignEmploymentRequest(
    string EmployeeRefId,
    string PositionRefId,
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo = null,
    decimal FtePercentage = 100m,
    string? Reason = null,
    bool EndExistingPrimary = false,
    string? ContractRefId = null);

internal sealed record UpdateEmploymentRequest(
    string AssignmentType,
    bool IsPrimary,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo = null,
    decimal FtePercentage = 100m,
    string? Reason = null);

internal sealed record EndEmploymentRequest(
    DateTimeOffset EffectiveTo,
    string? Reason = null);

internal sealed record MapEmploymentContractRequest(string? ContractRefId = null);

internal sealed record SearchEmploymentsRequest
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? EmployeeRefId { get; set; }
    public string? PositionRefId { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? OrgUnitRefId { get; set; }
    public string? AssignmentType { get; set; }
    public bool? IsPrimary { get; set; }
    public bool? IsActive { get; set; }
    public DateTimeOffset? AsOfUtc { get; set; }
}
