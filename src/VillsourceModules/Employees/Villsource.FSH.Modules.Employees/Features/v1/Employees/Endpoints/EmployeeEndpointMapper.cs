using FSH.Framework.Shared.Persistence;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Queries;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class EmployeeEndpointMapper
{
    internal static partial CreateEmployeeCommand ToCommand(this CreateEmployeeRequest request);
    internal static partial UpdateEmployeeCommand ToCommand(this UpdateEmployeeRequest request, string refId);
    internal static partial UpdateEmployeeStatusCommand ToCommand(this UpdateEmployeeStatusRequest request, string refId);
    internal static partial BindEmployeeUserCommand ToCommand(this BindEmployeeUserRequest request, string refId);
    internal static partial TerminateEmployeeCommand ToCommand(this TerminateEmployeeRequest request, string refId);

    internal static partial SearchEmployeesQuery ToQuery(this SearchEmployeesRequest request);
    internal static partial GetEmployeeLookupsQuery ToQuery(this GetEmployeeLookupsRequest request);

    internal static partial EmployeeSummaryResponse ToResponse(this EmployeeSummaryDto dto);
    internal static partial PagedResponse<EmployeeSummaryResponse> ToResponse(this PagedResponse<EmployeeSummaryDto> page);
    internal static partial EmployeeLookupResponse ToResponse(this EmployeeLookupDto dto);
    internal static partial IReadOnlyList<EmployeeLookupResponse> ToResponse(this IReadOnlyList<EmployeeLookupDto> dtos);
    internal static partial EmployeeDetailResponse ToResponse(this EmployeeDetailDto dto);
    internal static partial EmployeePrimaryPositionResponse ToResponse(this EmployeePrimaryPositionDto dto);
    internal static partial EmployeeEmploymentBriefResponse ToResponse(this EmployeeEmploymentBriefDto dto);
    internal static partial EmployeeContractBriefResponse ToResponse(this ContractBriefDto dto);
}
