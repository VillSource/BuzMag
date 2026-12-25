using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.Organization.Contracts.Constants;

namespace Villsource.BuzMag.Organization.Features.v1.LookupOptions.Specifications;

internal sealed record LookupOptionRow
{
    public required string Value { get; init; }
    public required string Label { get; init; }
    public string? Description { get; init; }
    public bool Disable { get; init; }
    public string? Code { get; init; }
    public string? InternationalName { get; init; }
    public int? HierarchyLevel { get; init; }
    public int? RankOrder { get; init; }
    public JobLevelCategory? JobLevelCategory { get; init; }
    public string? LegalEntityRefId { get; init; }
    public string? OrgUnitRefId { get; init; }
    public string? JobFamilyRefId { get; init; }
    public string? JobFamilyCode { get; init; }
    public string? JobFamilyName { get; init; }
    public string? DefaultJobGradeRefId { get; init; }
    public string? JobGradeCode { get; init; }
    public int? JobGradeRankOrder { get; init; }
    public string? OrganizationUnitTypeRefId { get; init; }
    public string? OrganizationUnitTypeCode { get; init; }
    public int? Depth { get; init; }
    public string? HierarchyPath { get; init; }
    public CostCenterFunctionType? FunctionType { get; init; }
    public string? CountryCode { get; init; }
    public string? BaseCurrency { get; init; }
    public bool? IsPrimaryLeadership { get; init; }
    public bool? IsPostingBlocked { get; init; }
    public bool? IsActive { get; init; }
}
