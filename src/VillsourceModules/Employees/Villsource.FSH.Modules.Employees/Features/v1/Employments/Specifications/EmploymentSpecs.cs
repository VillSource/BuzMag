using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Queries;
using Villsource.FSH.Modules.Employees.Domain.Employments;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Specifications;

public sealed class SearchEmploymentsSpec : Specification<Employment, EmploymentSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<Employment, object>>> SortMappings =
        new Dictionary<string, Expression<Func<Employment, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["employeeCode"] = a => a.Employee!.EmployeeCode,
            ["positionCode"] = a => a.PositionCode,
            ["positionTitle"] = a => a.PositionTitle,
            ["assignmentType"] = a => a.AssignmentType,
            ["isPrimary"] = a => a.IsPrimary,
            ["ftePercentage"] = a => a.FtePercentage,
            ["effectiveFrom"] = a => a.EffectiveFrom,
            ["effectiveTo"] = a => a.EffectiveTo ?? DateTimeOffset.MaxValue,
            ["isActive"] = a => a.IsActive,
            ["createdOnUtc"] = a => a.CreatedOnUtc
        };

    public SearchEmploymentsSpec(SearchEmploymentsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.EmployeeRefId))
        {
            var empRef = request.EmployeeRefId.Trim();
            Where(a => a.Employee != null && a.Employee.ReferenceId == empRef);
        }

        if (!string.IsNullOrWhiteSpace(request.PositionRefId))
        {
            var posRef = request.PositionRefId.Trim();
            Where(a => a.PositionRefId == posRef);
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(a => a.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            var ouRef = request.OrgUnitRefId.Trim();
            Where(a => a.OrgUnitRefId == ouRef);
        }

        if (!string.IsNullOrWhiteSpace(request.AssignmentType))
        {
            var typeKey = request.AssignmentType.Trim().ToUpperInvariant();
            Where(a => a.AssignmentType == typeKey);
        }

        if (request.IsPrimary.HasValue)
        {
            Where(a => a.IsPrimary == request.IsPrimary.Value);
        }

        if (request.IsActive.HasValue)
        {
            Where(a => a.IsActive == request.IsActive.Value);
        }

        if (request.AsOfUtc.HasValue)
        {
            var utc = request.AsOfUtc.Value.ToUniversalTime();
            Where(a => a.EffectiveFrom <= utc && (a.EffectiveTo == null || a.EffectiveTo >= utc));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            Where(a =>
                EF.Functions.ILike(a.PositionCode, $"%{keyword}%") ||
                EF.Functions.ILike(a.PositionTitle, $"%{keyword}%") ||
                (a.Employee != null && (
                    EF.Functions.ILike(a.Employee.EmployeeCode, $"%{keyword}%") ||
                    EF.Functions.ILike(a.Employee.FirstName, $"%{keyword}%") ||
                    EF.Functions.ILike(a.Employee.LastName, $"%{keyword}%") ||
                    EF.Functions.ILike(a.Employee.InternationalFirstName, $"%{keyword}%") ||
                    EF.Functions.ILike(a.Employee.InternationalLastName, $"%{keyword}%"))));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () =>
            {
                OrderByDescending(a => a.IsActive);
                ThenByDescending(a => a.IsPrimary);
                ThenByDescending(a => a.EffectiveFrom);
            },
            sortMappings: SortMappings);

        Select(a => new EmploymentSummaryDto(
            a.ReferenceId,
            a.Employee!.ReferenceId,
            a.Employee.EmployeeCode,
            a.Employee.MiddleName != null
                ? a.Employee.Title + " " + a.Employee.FirstName + " " + a.Employee.MiddleName + " " + a.Employee.LastName
                : a.Employee.Title + " " + a.Employee.FirstName + " " + a.Employee.LastName,
            a.Employee.InternationalMiddleName != null
                ? a.Employee.InternationalTitle + " " + a.Employee.InternationalFirstName + " " + a.Employee.InternationalMiddleName + " " + a.Employee.InternationalLastName
                : a.Employee.InternationalTitle + " " + a.Employee.InternationalFirstName + " " + a.Employee.InternationalLastName,
            a.Employee.UserId,
            a.PositionRefId,
            a.PositionCode,
            a.PositionTitle,
            a.LegalEntityRefId,
            a.OrgUnitRefId,
            a.AssignmentType,
            a.IsPrimary,
            a.FtePercentage,
            a.EffectiveFrom,
            a.EffectiveTo,
            a.IsActive,
            a.Contracts
                .Where(c => !c.IsDeleted && c.IsActive)
                .OrderByDescending(c => c.StartDate)
                .Select(c => c.ReferenceId)
                .FirstOrDefault(),
            a.Contracts
                .Where(c => !c.IsDeleted && c.IsActive)
                .OrderByDescending(c => c.StartDate)
                .Select(c => c.ContractNumber)
                .FirstOrDefault()));
    }
}

public sealed class GetEmploymentByRefIdSpec : global::FSH.Framework.Persistence.Specifications.Specification<Employment>
{
    public GetEmploymentByRefIdSpec(string refId)
    {
        Where(a => a.ReferenceId == refId);
        Include(a => a.Employee!);
        Include(a => a.Contracts);
    }
}
