using System.Diagnostics.CodeAnalysis;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Dtos;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class EmployeeMapper
{
    [MapProperty(nameof(Employee.ReferenceId), nameof(EmployeeDetailDto.RefId))]
    [MapPropertyFromSource(nameof(EmployeeDetailDto.Employments), Use = nameof(MapEmployments))]
    [MapPropertyFromSource(nameof(EmployeeDetailDto.ActiveContract), Use = nameof(MapActiveContract))]
    [MapPropertyFromSource(nameof(EmployeeDetailDto.CreatedOnUtc), Use = nameof(GetCreatedOnUtc))]
    [MapPropertyFromSource(nameof(EmployeeDetailDto.LastModifiedOnUtc), Use = nameof(GetLastModifiedOnUtc))]
    public static partial EmployeeDetailDto ToDetailDto(this Employee entity);

    [MapProperty(nameof(Employment.ReferenceId), nameof(EmployeeEmploymentBriefDto.RefId))]
    public static partial EmployeeEmploymentBriefDto ToBriefDto(this Employment employment);

    [MapProperty(nameof(EmploymentContract.ReferenceId), nameof(ContractBriefDto.RefId))]
    public static partial ContractBriefDto ToContractBriefDto(this EmploymentContract contract);

    public static EmployeeDirectoryItemDto ToDirectoryItemDto(this Employee entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var primary = entity.Employments
            .Where(a => !a.IsDeleted && a.IsActive && a.IsPrimary)
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefault();

        return new EmployeeDirectoryItemDto(
            RefId: entity.ReferenceId,
            EmployeeCode: entity.EmployeeCode,
            LegalEntityRefId: entity.LegalEntityRefId,
            UserId: entity.UserId,
            Title: entity.Title,
            FirstName: entity.FirstName,
            MiddleName: entity.MiddleName,
            LastName: entity.LastName,
            InternationalTitle: entity.InternationalTitle,
            InternationalFirstName: entity.InternationalFirstName,
            InternationalMiddleName: entity.InternationalMiddleName,
            InternationalLastName: entity.InternationalLastName,
            Nickname: entity.Nickname,
            WorkEmail: entity.WorkEmail,
            WorkPhone: entity.WorkPhone,
            AvatarUrl: entity.AvatarUrl,
            Status: entity.Status,
            EmploymentType: entity.EmploymentType,
            IsActive: entity.IsActive,
            PrimaryPositionRefId: primary?.PositionRefId,
            PrimaryPositionCode: primary?.PositionCode,
            PrimaryPositionTitle: primary?.PositionTitle,
            PrimaryOrgUnitRefId: primary?.OrgUnitRefId);
    }

    private static DateTimeOffset GetCreatedOnUtc(Employee entity) => entity.CreatedOnUtc;
    private static DateTimeOffset? GetLastModifiedOnUtc(Employee entity) => entity.LastModifiedOnUtc;

    private static ContractBriefDto? MapActiveContract(Employee entity) =>
        entity.Contracts
            .Where(c => !c.IsDeleted && c.IsActive)
            .OrderByDescending(c => c.StartDate)
            .Select(c => c.ToContractBriefDto())
            .FirstOrDefault();

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<EmployeeEmploymentBriefDto> MapEmployments(Employee entity) =>
        entity.Employments
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.IsActive)
            .ThenByDescending(a => a.IsPrimary)
            .ThenByDescending(a => a.EffectiveFrom)
            .Select(a => a.ToBriefDto())
            .ToList();
}
