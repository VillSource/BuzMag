using System.ComponentModel;

namespace Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Endpoints;

internal sealed record GetOrganizationUnitTypeLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or '-code'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against option name, international name, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetJobGradeLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'rankOrder' or 'name'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against option name, international name, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetJobFamilyLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or '-code'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against option name, international name, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetDocumentTypeLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or 'code'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against option name, code, or module name.")]
    public string? Keyword { get; set; }
}

internal sealed record GetPositionLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or '-rankOrder'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against position title, international title, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional organization unit reference ID filter.")]
    public string? OrgUnitRefId { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetJobLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or '-code'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against job name, international name, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional job family reference ID filter.")]
    public string? JobFamilyRefId { get; set; }

    [Description("Optional job grade reference ID filter.")]
    public string? JobGradeRefId { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetCostCenterLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or '-code'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against cost center name, international name, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional legal entity reference ID filter.")]
    public string? LegalEntityRefId { get; set; }

    [Description("Optional cost center function type key filter.")]
    public string? FunctionType { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetOrganizationUnitLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or 'depth'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against organization unit name, international name, or code.")]
    public string? Keyword { get; set; }

    [Description("Optional legal entity reference ID filter.")]
    public string? LegalEntityRefId { get; set; }

    [Description("Optional active status filter (when omitted, inactive items are returned with disable=true).")]
    public bool? IsActive { get; set; }
}

internal sealed record GetLegalEntityLookupOptionsRequest
{
    [Description("1-based page number (default: 1).")]
    public int? PageNumber { get; set; }

    [Description("Number of items per page (default: 20, max: 100).")]
    public int? PageSize { get; set; }

    [Description("Multi-column sort expression, e.g. 'name' or '-code'.")]
    public string? Sort { get; set; }

    [Description("Optional search keyword matched against legal name, international name, or code.")]
    public string? Keyword { get; set; }
}
