using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Queries;
using Villsource.FSH.Modules.Employees.Domain.Employees;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Specifications;

public sealed class SearchEmployeesSpec : Specification<Employee, EmployeeSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<Employee, object>>> SortMappings =
        new Dictionary<string, Expression<Func<Employee, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["employeeCode"] = e => e.EmployeeCode,
            ["firstName"] = e => e.FirstName,
            ["lastName"] = e => e.LastName,
            ["internationalFirstName"] = e => e.InternationalFirstName,
            ["internationalLastName"] = e => e.InternationalLastName,
            ["workEmail"] = e => e.WorkEmail,
            ["hireDate"] = e => e.HireDate,
            ["status"] = e => e.Status,
            ["isActive"] = e => e.IsActive,
            ["createdOnUtc"] = e => e.CreatedOnUtc
        };

    public SearchEmployeesSpec(SearchEmployeesQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(e => e.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            var ouRef = request.OrgUnitRefId.Trim();
            Where(e => e.Employments.Any(a => !a.IsDeleted && a.IsActive && a.OrgUnitRefId == ouRef));
        }

        if (!string.IsNullOrWhiteSpace(request.PositionRefId))
        {
            var posRef = request.PositionRefId.Trim();
            Where(e => e.Employments.Any(a => !a.IsDeleted && a.IsActive && a.PositionRefId == posRef));
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = request.Status.Trim().ToUpperInvariant();
            Where(e => e.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(request.EmploymentType))
        {
            var empType = request.EmploymentType.Trim().ToUpperInvariant();
            Where(e => e.EmploymentType == empType);
        }

        if (request.HasUserAccount.HasValue)
        {
            Where(e => request.HasUserAccount.Value ? e.UserId != null : e.UserId == null);
        }

        if (request.IsActive.HasValue)
        {
            Where(e => e.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            Where(e =>
                EF.Functions.ILike(e.EmployeeCode, $"%{keyword}%") ||
                EF.Functions.ILike(e.FirstName, $"%{keyword}%") ||
                EF.Functions.ILike(e.LastName, $"%{keyword}%") ||
                EF.Functions.ILike(e.InternationalFirstName, $"%{keyword}%") ||
                EF.Functions.ILike(e.InternationalLastName, $"%{keyword}%") ||
                (e.Nickname != null && EF.Functions.ILike(e.Nickname, $"%{keyword}%")) ||
                EF.Functions.ILike(e.WorkEmail, $"%{keyword}%"));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(e => e.EmployeeCode),
            sortMappings: SortMappings);

        Select(e => new EmployeeSummaryDto(
            e.ReferenceId,
            e.LegalEntityRefId,
            e.EmployeeCode,
            e.UserId,
            e.Title,
            e.FirstName,
            e.MiddleName,
            e.LastName,
            e.InternationalTitle,
            e.InternationalFirstName,
            e.InternationalMiddleName,
            e.InternationalLastName,
            e.Nickname,
            e.WorkEmail,
            e.WorkPhone,
            e.AvatarUrl,
            e.EmploymentType,
            e.Status,
            e.HireDate,
            e.IsActive,
            e.Employments
                .Where(a => !a.IsDeleted && a.IsActive && a.IsPrimary)
                .OrderByDescending(a => a.EffectiveFrom)
                .Select(a => new EmployeePrimaryPositionDto(
                    a.ReferenceId,
                    a.PositionRefId,
                    a.PositionCode,
                    a.PositionTitle,
                    a.LegalEntityRefId,
                    a.OrgUnitRefId,
                    a.EffectiveFrom,
                    a.EffectiveTo))
                .FirstOrDefault()));
    }
}

public sealed class GetEmployeeByRefIdSpec : global::FSH.Framework.Persistence.Specifications.Specification<Employee>
{
    public GetEmployeeByRefIdSpec(string refId)
    {
        Where(e => e.ReferenceId == refId);
        Include(e => e.Employments);
        Include(e => e.Contracts);
    }
}

public sealed class GetEmployeeByUserIdSpec : global::FSH.Framework.Persistence.Specifications.Specification<Employee>
{
    public GetEmployeeByUserIdSpec(string userId)
    {
        Where(e => e.UserId == userId);
        Include(e => e.Employments);
        Include(e => e.Contracts);
    }
}
