using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;
using Villsource.FSH.Modules.Organization.Domain.CostCenters;
using Villsource.FSH.Modules.Organization.Domain.DocumentTypes;
using Villsource.FSH.Modules.Organization.Domain.JobFamilies;
using Villsource.FSH.Modules.Organization.Domain.JobGrades;
using Villsource.FSH.Modules.Organization.Domain.Jobs;
using Villsource.FSH.Modules.Organization.Domain.LegalEntities;
using Villsource.FSH.Modules.Organization.Domain.OrganizationUnits;
using Villsource.FSH.Modules.Organization.Domain.OrganizationUnitTypes;
using Position = Villsource.FSH.Modules.Organization.Domain.Positions.Position;

namespace Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Specifications;

internal sealed class OrganizationUnitTypeLookupOptionsSpec : Specification<OrganizationUnitType, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<OrganizationUnitType, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = t => t.Code,
            ["name"] = t => t.Name,
            ["internationalName"] = t => t.InternationalName,
            ["hierarchyLevel"] = t => t.HierarchyLevel,
            ["isActive"] = t => t.IsActive
        };

    public OrganizationUnitTypeLookupOptionsSpec(GetOrganizationUnitTypeLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(t => t.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(t =>
                    EF.Functions.ILike(t.Name, pattern) ||
                    EF.Functions.ILike(t.InternationalName, pattern) ||
                    EF.Functions.ILike(t.Code, pattern));
            }
            else
            {
                Where(t =>
                    t.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    t.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    t.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderBy(t => t.HierarchyLevel);
                ThenBy(t => t.Code);
            },
            sortMappings: SortMappings);

        Select(t => new LookupOptionRow
        {
            Value = t.ReferenceId,
            Label = t.Name,
            Description = t.Description,
            Disable = !t.IsActive,
            Code = t.Code,
            InternationalName = t.InternationalName,
            HierarchyLevel = t.HierarchyLevel,
            IsActive = t.IsActive
        });
    }
}

internal sealed class JobGradeLookupOptionsSpec : Specification<JobGrade, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<JobGrade, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = g => g.Code,
            ["name"] = g => g.Name,
            ["internationalName"] = g => g.InternationalName,
            ["rankOrder"] = g => g.RankOrder,
            ["isActive"] = g => g.IsActive
        };

    public JobGradeLookupOptionsSpec(GetJobGradeLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(g => g.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(g =>
                    EF.Functions.ILike(g.Name, pattern) ||
                    EF.Functions.ILike(g.InternationalName, pattern) ||
                    EF.Functions.ILike(g.Code, pattern));
            }
            else
            {
                Where(g =>
                    g.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    g.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    g.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderBy(g => g.RankOrder);
                ThenBy(g => g.Code);
            },
            sortMappings: SortMappings);

        Select(g => new LookupOptionRow
        {
            Value = g.ReferenceId,
            Label = g.Name,
            Description = g.Description,
            Disable = !g.IsActive,
            Code = g.Code,
            InternationalName = g.InternationalName,
            RankOrder = g.RankOrder,
            JobLevelCategory = g.JobLevelCategory,
            IsActive = g.IsActive
        });
    }
}

internal sealed class JobFamilyLookupOptionsSpec : Specification<JobFamily, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<JobFamily, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = f => f.Code,
            ["name"] = f => f.Name,
            ["internationalName"] = f => f.InternationalName,
            ["isActive"] = f => f.IsActive
        };

    public JobFamilyLookupOptionsSpec(GetJobFamilyLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(f => f.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(f =>
                    EF.Functions.ILike(f.Name, pattern) ||
                    EF.Functions.ILike(f.InternationalName, pattern) ||
                    EF.Functions.ILike(f.Code, pattern));
            }
            else
            {
                Where(f =>
                    f.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    f.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    f.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(f => f.Code),
            sortMappings: SortMappings);

        Select(f => new LookupOptionRow
        {
            Value = f.ReferenceId,
            Label = f.Name,
            Description = f.Description,
            Disable = !f.IsActive,
            Code = f.Code,
            InternationalName = f.InternationalName,
            IsActive = f.IsActive
        });
    }
}

internal sealed class DocumentTypeLookupOptionsSpec : Specification<DocumentType, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<DocumentType, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = d => d.Code,
            ["name"] = d => d.Name,
            ["moduleName"] = d => d.ModuleName
        };

    public DocumentTypeLookupOptionsSpec(GetDocumentTypeLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(d =>
                    EF.Functions.ILike(d.Name, pattern) ||
                    EF.Functions.ILike(d.Code, pattern) ||
                    EF.Functions.ILike(d.ModuleName, pattern));
            }
            else
            {
                Where(d =>
                    d.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    d.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    d.ModuleName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderBy(d => d.ModuleName);
                ThenBy(d => d.Code);
            },
            sortMappings: SortMappings);

        Select(d => new LookupOptionRow
        {
            Value = d.Code,
            Label = d.Name,
            Description = d.Description,
            Disable = false,
            Code = d.Code,
            ModuleName = d.ModuleName
        });
    }
}

internal sealed class PositionLookupOptionsSpec : Specification<Position, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<Position, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = p => p.Code,
            ["name"] = p => p.Title,
            ["title"] = p => p.Title,
            ["internationalTitle"] = p => p.InternationalTitle,
            ["rankOrder"] = p => p.JobGrade!.RankOrder,
            ["isActive"] = p => p.IsActive
        };

    public PositionLookupOptionsSpec(GetPositionLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            string ouRefId = request.OrgUnitRefId.Trim();
            Where(p => p.OrgUnit != null && p.OrgUnit.ReferenceId == ouRefId);
        }

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(p => p.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(p =>
                    EF.Functions.ILike(p.Title, pattern) ||
                    EF.Functions.ILike(p.InternationalTitle, pattern) ||
                    EF.Functions.ILike(p.Code, pattern));
            }
            else
            {
                Where(p =>
                    p.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    p.InternationalTitle.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    p.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderByDescending(p => p.JobGrade!.RankOrder);
                ThenBy(p => p.Code);
            },
            sortMappings: SortMappings);

        Select(p => new LookupOptionRow
        {
            Value = p.ReferenceId,
            Label = p.Title,
            Description = p.Description,
            Disable = !p.IsActive,
            Code = p.Code,
            InternationalName = p.InternationalTitle,
            LegalEntityRefId = p.LegalEntity!.ReferenceId,
            OrgUnitRefId = p.OrgUnit != null ? p.OrgUnit.ReferenceId : null,
            JobGradeCode = p.JobGrade!.Code,
            JobGradeRankOrder = p.JobGrade!.RankOrder,
            IsPrimaryLeadership = p.IsPrimaryLeadership,
            IsActive = p.IsActive
        });
    }
}

internal sealed class JobLookupOptionsSpec : Specification<Job, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<Job, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = j => j.Code,
            ["name"] = j => j.Name,
            ["internationalName"] = j => j.InternationalName,
            ["rankOrder"] = j => j.DefaultJobGrade!.RankOrder,
            ["isActive"] = j => j.IsActive
        };

    public JobLookupOptionsSpec(GetJobLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.JobFamilyRefId))
        {
            string familyRefId = request.JobFamilyRefId.Trim();
            Where(j => j.JobFamily != null && j.JobFamily.ReferenceId == familyRefId);
        }

        if (!string.IsNullOrWhiteSpace(request.JobGradeRefId))
        {
            string gradeRefId = request.JobGradeRefId.Trim();
            Where(j => j.DefaultJobGrade != null && j.DefaultJobGrade.ReferenceId == gradeRefId);
        }

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(j => j.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(j =>
                    EF.Functions.ILike(j.Name, pattern) ||
                    EF.Functions.ILike(j.InternationalName, pattern) ||
                    EF.Functions.ILike(j.Code, pattern));
            }
            else
            {
                Where(j =>
                    j.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    j.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    j.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(j => j.Code),
            sortMappings: SortMappings);

        Select(j => new LookupOptionRow
        {
            Value = j.ReferenceId,
            Label = j.Name,
            Description = j.Description,
            Disable = !j.IsActive,
            Code = j.Code,
            InternationalName = j.InternationalName,
            JobFamilyRefId = j.JobFamily != null ? j.JobFamily.ReferenceId : null,
            JobFamilyCode = j.JobFamily != null ? j.JobFamily.Code : null,
            JobFamilyName = j.JobFamily != null ? j.JobFamily.Name : null,
            DefaultJobGradeRefId = j.DefaultJobGrade!.ReferenceId,
            JobGradeCode = j.DefaultJobGrade!.Code,
            JobGradeRankOrder = j.DefaultJobGrade!.RankOrder,
            IsActive = j.IsActive
        });
    }
}

internal sealed class CostCenterLookupOptionsSpec : Specification<CostCenter, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<CostCenter, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = c => c.Code,
            ["name"] = c => c.Name,
            ["internationalName"] = c => c.InternationalName,
            ["functionType"] = c => c.FunctionType,
            ["isActive"] = c => c.IsActive
        };

    public CostCenterLookupOptionsSpec(GetCostCenterLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            string legalEntityRefId = request.LegalEntityRefId.Trim();
            Where(c => c.LegalEntity != null && c.LegalEntity.ReferenceId == legalEntityRefId);
        }

        if (!string.IsNullOrWhiteSpace(request.FunctionType))
        {
            var functionType = CostCenterFunctionType.FromKey(request.FunctionType);
            Where(c => c.FunctionType == functionType);
        }

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(c => c.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(c =>
                    EF.Functions.ILike(c.Name, pattern) ||
                    EF.Functions.ILike(c.InternationalName, pattern) ||
                    EF.Functions.ILike(c.Code, pattern));
            }
            else
            {
                Where(c =>
                    c.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    c.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    c.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(c => c.Code),
            sortMappings: SortMappings);

        Select(c => new LookupOptionRow
        {
            Value = c.ReferenceId,
            Label = c.Name,
            Description = c.Description,
            Disable = !c.IsActive,
            Code = c.Code,
            InternationalName = c.InternationalName,
            LegalEntityRefId = c.LegalEntity!.ReferenceId,
            FunctionType = c.FunctionType,
            IsPostingBlocked = c.IsPostingBlocked,
            IsActive = c.IsActive
        });
    }
}

internal sealed class OrganizationUnitLookupOptionsSpec : Specification<OrganizationUnit, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<OrganizationUnit, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = u => u.Code,
            ["name"] = u => u.Name,
            ["internationalName"] = u => u.InternationalName,
            ["depth"] = u => u.Depth,
            ["isActive"] = u => u.IsActive
        };

    public OrganizationUnitLookupOptionsSpec(GetOrganizationUnitLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            string legalEntityRefId = request.LegalEntityRefId.Trim();
            Where(u => u.LegalEntity != null && u.LegalEntity.ReferenceId == legalEntityRefId);
        }

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(u => u.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(u =>
                    EF.Functions.ILike(u.Name, pattern) ||
                    EF.Functions.ILike(u.InternationalName, pattern) ||
                    EF.Functions.ILike(u.Code, pattern));
            }
            else
            {
                Where(u =>
                    u.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    u.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    u.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderBy(u => u.Depth);
                ThenBy(u => u.Code);
            },
            sortMappings: SortMappings);

        Select(u => new LookupOptionRow
        {
            Value = u.ReferenceId,
            Label = u.Name,
            Description = u.Description,
            Disable = !u.IsActive,
            Code = u.Code,
            InternationalName = u.InternationalName,
            LegalEntityRefId = u.LegalEntity != null ? u.LegalEntity.ReferenceId : null,
            OrganizationUnitTypeRefId = u.OrganizationUnitType!.ReferenceId,
            OrganizationUnitTypeCode = u.OrganizationUnitType!.Code,
            Depth = u.Depth,
            HierarchyPath = u.HierarchyPath,
            IsActive = u.IsActive
        });
    }
}

internal sealed class LegalEntityLookupOptionsSpec : Specification<LegalEntity, LookupOptionRow>
{
    private static readonly Dictionary<string, Expression<Func<LegalEntity, object>>> SortMappings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = e => e.Code,
            ["name"] = e => e.LegalName,
            ["legalName"] = e => e.LegalName,
            ["internationalName"] = e => e.InternationalName,
            ["countryCode"] = e => e.CountryCode
        };

    public LegalEntityLookupOptionsSpec(GetLegalEntityLookupOptionsQuery request, bool useILike)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{keyword}%";
                Where(e =>
                    EF.Functions.ILike(e.LegalName, pattern) ||
                    EF.Functions.ILike(e.InternationalName, pattern) ||
                    EF.Functions.ILike(e.Code, pattern) ||
                    (e.Profile.TradeName != null && EF.Functions.ILike(e.Profile.TradeName, pattern)));
            }
            else
            {
                Where(e =>
                    e.LegalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    e.InternationalName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    e.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(e => e.Code),
            sortMappings: SortMappings);

        if (useILike)
        {
            Select(e => new LookupOptionRow
            {
                Value = e.ReferenceId,
                Label = e.LegalName,
                Description = e.Profile.TradeName,
                Disable = false,
                Code = e.Code,
                InternationalName = e.InternationalName,
                CountryCode = e.CountryCode,
                BaseCurrency = e.BaseCurrency
            });
        }
        else
        {
            Select(e => new LookupOptionRow
            {
                Value = e.ReferenceId,
                Label = e.LegalName,
                Description = null,
                Disable = false,
                Code = e.Code,
                InternationalName = e.InternationalName,
                CountryCode = e.CountryCode,
                BaseCurrency = e.BaseCurrency
            });
        }
    }
}
