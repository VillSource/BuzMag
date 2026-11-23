using FSH.Framework.Shared.Persistence;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Queries;

namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class ContractEndpointMapper
{
    internal static partial CreateContractCommand ToCommand(this CreateContractRequest request);
    internal static partial UpdateContractCommand ToCommand(this UpdateContractRequest request, string refId);
    internal static partial ActivateContractCommand ToCommand(this ActivateContractRequest request, string refId);
    internal static partial RenewContractCommand ToCommand(this RenewContractRequest request, string refId);
    internal static partial TerminateContractCommand ToCommand(this TerminateContractRequest request, string refId);

    internal static partial SearchContractsQuery ToQuery(this SearchContractsRequest request);

    internal static partial ContractSummaryResponse ToResponse(this ContractSummaryDto dto);
    internal static partial IReadOnlyList<ContractSummaryResponse> ToResponse(this IReadOnlyList<ContractSummaryDto> dtos);
    internal static partial PagedResponse<ContractSummaryResponse> ToResponse(this PagedResponse<ContractSummaryDto> page);
    internal static partial ContractDetailResponse ToResponse(this ContractDetailDto dto);
}
