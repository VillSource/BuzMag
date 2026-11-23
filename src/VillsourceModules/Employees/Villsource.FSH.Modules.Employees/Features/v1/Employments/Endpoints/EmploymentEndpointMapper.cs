using FSH.Framework.Shared.Persistence;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Queries;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Endpoints;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class EmploymentEndpointMapper
{
    internal static partial AssignEmploymentCommand ToCommand(this AssignEmploymentRequest request);
    internal static partial UpdateEmploymentCommand ToCommand(this UpdateEmploymentRequest request, string refId);
    internal static partial EndEmploymentCommand ToCommand(this EndEmploymentRequest request, string refId);
    internal static partial MapEmploymentContractCommand ToCommand(this MapEmploymentContractRequest request, string refId);

    internal static partial SearchEmploymentsQuery ToQuery(this SearchEmploymentsRequest request);

    internal static partial EmploymentSummaryResponse ToResponse(this EmploymentSummaryDto dto);
    internal static partial IReadOnlyList<EmploymentSummaryResponse> ToResponse(this IReadOnlyList<EmploymentSummaryDto> dtos);
    internal static partial PagedResponse<EmploymentSummaryResponse> ToResponse(this PagedResponse<EmploymentSummaryDto> page);
    internal static partial EmploymentDetailResponse ToResponse(this EmploymentDetailDto dto);
    internal static partial EmployeeContractBriefResponse ToResponse(this ContractBriefDto dto);
    internal static partial IncumbentEmployeeResponse ToResponse(this EmployeeDirectoryItemDto dto);
    internal static partial PositionIncumbentResponse ToResponse(this PositionIncumbentDto dto);
    internal static partial IReadOnlyList<PositionIncumbentResponse> ToResponse(this IReadOnlyList<PositionIncumbentDto> dtos);
}
