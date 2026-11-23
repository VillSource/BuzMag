using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Dtos;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Mappers;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Mappers;

public static class EmploymentMapper
{
    public static EmploymentDetailDto ToDetailDto(this Employment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var employee = entity.Employee
            ?? throw new InvalidOperationException($"Employee navigation was not loaded for employment '{entity.ReferenceId}'.");

        var contracts = entity.Contracts
            .Where(c => !c.IsDeleted)
            .OrderByDescending(c => c.IsActive)
            .ThenByDescending(c => c.StartDate)
            .Select(c => c.ToContractBriefDto())
            .ToList();

        ContractBriefDto? activeContract = contracts.Find(c => c.IsActive);

        return new EmploymentDetailDto(
            RefId: entity.ReferenceId,
            EmployeeRefId: employee.ReferenceId,
            EmployeeCode: employee.EmployeeCode,
            EmployeeFullName: FormatFullName(employee.Title, employee.FirstName, employee.MiddleName, employee.LastName),
            EmployeeInternationalFullName: FormatFullName(
                employee.InternationalTitle,
                employee.InternationalFirstName,
                employee.InternationalMiddleName,
                employee.InternationalLastName),
            UserId: employee.UserId,
            PositionRefId: entity.PositionRefId,
            PositionCode: entity.PositionCode,
            PositionTitle: entity.PositionTitle,
            LegalEntityRefId: entity.LegalEntityRefId,
            OrgUnitRefId: entity.OrgUnitRefId,
            AssignmentType: entity.AssignmentType,
            IsPrimary: entity.IsPrimary,
            FtePercentage: entity.FtePercentage,
            EffectiveFrom: entity.EffectiveFrom,
            EffectiveTo: entity.EffectiveTo,
            Reason: entity.Reason,
            IsActive: entity.IsActive,
            ActiveContract: activeContract,
            Contracts: contracts,
            CreatedOnUtc: entity.CreatedOnUtc,
            LastModifiedOnUtc: entity.LastModifiedOnUtc);
    }

    public static EmploymentSummaryDto ToSummaryDto(this Employment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var employee = entity.Employee
            ?? throw new InvalidOperationException($"Employee navigation was not loaded for employment '{entity.ReferenceId}'.");

        var activeContract = entity.Contracts
            .Where(c => !c.IsDeleted && c.IsActive)
            .OrderByDescending(c => c.StartDate)
            .FirstOrDefault();

        return new EmploymentSummaryDto(
            RefId: entity.ReferenceId,
            EmployeeRefId: employee.ReferenceId,
            EmployeeCode: employee.EmployeeCode,
            EmployeeFullName: FormatFullName(employee.Title, employee.FirstName, employee.MiddleName, employee.LastName),
            EmployeeInternationalFullName: FormatFullName(
                employee.InternationalTitle,
                employee.InternationalFirstName,
                employee.InternationalMiddleName,
                employee.InternationalLastName),
            UserId: employee.UserId,
            PositionRefId: entity.PositionRefId,
            PositionCode: entity.PositionCode,
            PositionTitle: entity.PositionTitle,
            LegalEntityRefId: entity.LegalEntityRefId,
            OrgUnitRefId: entity.OrgUnitRefId,
            AssignmentType: entity.AssignmentType,
            IsPrimary: entity.IsPrimary,
            FtePercentage: entity.FtePercentage,
            EffectiveFrom: entity.EffectiveFrom,
            EffectiveTo: entity.EffectiveTo,
            IsActive: entity.IsActive,
            ActiveContractRefId: activeContract?.ReferenceId,
            ActiveContractNumber: activeContract?.ContractNumber);
    }

    internal static string FormatFullName(string title, string firstName, string? middleName, string lastName) =>
        string.IsNullOrWhiteSpace(middleName)
            ? $"{title} {firstName} {lastName}".Trim()
            : $"{title} {firstName} {middleName} {lastName}".Trim();
}
