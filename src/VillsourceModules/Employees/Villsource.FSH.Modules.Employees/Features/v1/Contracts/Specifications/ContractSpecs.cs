using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Queries;
using Villsource.FSH.Modules.Employees.Domain.Contracts;

namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Specifications;

public sealed class SearchContractsSpec : Specification<EmploymentContract, ContractSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<EmploymentContract, object>>> SortMappings =
        new Dictionary<string, Expression<Func<EmploymentContract, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["contractNumber"] = c => c.ContractNumber,
            ["contractType"] = c => c.ContractType,
            ["status"] = c => c.Status,
            ["startDate"] = c => c.StartDate,
            ["endDate"] = c => c.EndDate ?? DateTimeOffset.MaxValue,
            ["signedDate"] = c => c.SignedDate ?? DateTimeOffset.MinValue,
            ["baseSalary"] = c => c.BaseSalary ?? 0m,
            ["isActive"] = c => c.IsActive,
            ["createdOnUtc"] = c => c.CreatedOnUtc
        };

    public SearchContractsSpec(SearchContractsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.EmployeeRefId))
        {
            var empRef = request.EmployeeRefId.Trim();
            Where(c => c.Employee != null && c.Employee.ReferenceId == empRef);
        }

        if (!string.IsNullOrWhiteSpace(request.EmploymentRefId))
        {
            var empAssignRef = request.EmploymentRefId.Trim();
            Where(c => c.Employment != null && c.Employment.ReferenceId == empAssignRef);
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(c => c.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.ContractType))
        {
            var typeKey = request.ContractType.Trim().ToUpperInvariant();
            Where(c => c.ContractType == typeKey);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var statusKey = request.Status.Trim().ToUpperInvariant();
            Where(c => c.Status == statusKey);
        }

        if (request.IsActive.HasValue)
        {
            Where(c => c.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            Where(c =>
                EF.Functions.ILike(c.ContractNumber, $"%{keyword}%") ||
                (c.Employee != null && (
                    EF.Functions.ILike(c.Employee.EmployeeCode, $"%{keyword}%") ||
                    EF.Functions.ILike(c.Employee.FirstName, $"%{keyword}%") ||
                    EF.Functions.ILike(c.Employee.LastName, $"%{keyword}%"))) ||
                (c.Employment != null && EF.Functions.ILike(c.Employment.PositionTitle, $"%{keyword}%")));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderByDescending(c => c.IsActive);
                ThenByDescending(c => c.StartDate);
            },
            sortMappings: SortMappings);

        Select(c => new ContractSummaryDto(
            c.ReferenceId,
            c.Employee!.ReferenceId,
            c.Employee.EmployeeCode,
            c.Employee.MiddleName != null
                ? c.Employee.Title + " " + c.Employee.FirstName + " " + c.Employee.MiddleName + " " + c.Employee.LastName
                : c.Employee.Title + " " + c.Employee.FirstName + " " + c.Employee.LastName,
            c.Employment != null ? c.Employment.ReferenceId : null,
            c.Employment != null ? c.Employment.PositionCode : null,
            c.Employment != null ? c.Employment.PositionTitle : null,
            c.LegalEntityRefId,
            c.ContractNumber,
            c.ContractType,
            c.Status,
            c.StartDate,
            c.EndDate,
            c.SignedDate,
            c.ProbationDays,
            c.NoticePeriodDays,
            c.BaseSalary,
            c.Currency,
            c.PayFrequency,
            c.IsActive));
    }
}

public sealed class GetContractByRefIdSpec : global::FSH.Framework.Persistence.Specifications.Specification<EmploymentContract>
{
    public GetContractByRefIdSpec(string refId)
    {
        Where(c => c.ReferenceId == refId);
        Include(c => c.Employee!);
        Include(c => c.Employment!);
    }
}
