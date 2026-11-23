using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Features.v1.Employments.Mappers;

namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Mappers;

public static class ContractMapper
{
    public static ContractDetailDto ToDetailDto(this EmploymentContract entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var employee = entity.Employee
            ?? throw new InvalidOperationException($"Employee navigation was not loaded for contract '{entity.ReferenceId}'.");

        return new ContractDetailDto(
            RefId: entity.ReferenceId,
            EmployeeRefId: employee.ReferenceId,
            EmployeeCode: employee.EmployeeCode,
            EmployeeFullName: EmploymentMapper.FormatFullName(employee.Title, employee.FirstName, employee.MiddleName, employee.LastName),
            EmployeeInternationalFullName: EmploymentMapper.FormatFullName(
                employee.InternationalTitle,
                employee.InternationalFirstName,
                employee.InternationalMiddleName,
                employee.InternationalLastName),
            EmploymentRefId: entity.Employment?.ReferenceId,
            PositionRefId: entity.Employment?.PositionRefId,
            PositionCode: entity.Employment?.PositionCode,
            PositionTitle: entity.Employment?.PositionTitle,
            LegalEntityRefId: entity.LegalEntityRefId,
            ContractNumber: entity.ContractNumber,
            ContractType: entity.ContractType,
            Status: entity.Status,
            StartDate: entity.StartDate,
            EndDate: entity.EndDate,
            SignedDate: entity.SignedDate,
            ProbationDays: entity.ProbationDays,
            NoticePeriodDays: entity.NoticePeriodDays,
            BaseSalary: entity.BaseSalary,
            Currency: entity.Currency,
            PayFrequency: entity.PayFrequency,
            WorkSchedule: entity.WorkSchedule,
            WorkLocation: entity.WorkLocation,
            DocumentFileRefId: entity.DocumentFileRefId,
            Notes: entity.Notes,
            TerminationDate: entity.TerminationDate,
            TerminationReason: entity.TerminationReason,
            IsActive: entity.IsActive,
            CreatedOnUtc: entity.CreatedOnUtc,
            LastModifiedOnUtc: entity.LastModifiedOnUtc);
    }

    public static ContractSummaryDto ToSummaryDto(this EmploymentContract entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var employee = entity.Employee
            ?? throw new InvalidOperationException($"Employee navigation was not loaded for contract '{entity.ReferenceId}'.");

        return new ContractSummaryDto(
            RefId: entity.ReferenceId,
            EmployeeRefId: employee.ReferenceId,
            EmployeeCode: employee.EmployeeCode,
            EmployeeFullName: EmploymentMapper.FormatFullName(employee.Title, employee.FirstName, employee.MiddleName, employee.LastName),
            EmploymentRefId: entity.Employment?.ReferenceId,
            PositionCode: entity.Employment?.PositionCode,
            PositionTitle: entity.Employment?.PositionTitle,
            LegalEntityRefId: entity.LegalEntityRefId,
            ContractNumber: entity.ContractNumber,
            ContractType: entity.ContractType,
            Status: entity.Status,
            StartDate: entity.StartDate,
            EndDate: entity.EndDate,
            SignedDate: entity.SignedDate,
            ProbationDays: entity.ProbationDays,
            NoticePeriodDays: entity.NoticePeriodDays,
            BaseSalary: entity.BaseSalary,
            Currency: entity.Currency,
            PayFrequency: entity.PayFrequency,
            IsActive: entity.IsActive);
    }
}
