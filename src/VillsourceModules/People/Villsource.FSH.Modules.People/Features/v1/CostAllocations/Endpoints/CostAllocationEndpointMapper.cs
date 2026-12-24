using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class CostAllocationEndpointMapper
{
    [MapValue(nameof(EndWorkerCostAllocationScheduleCommand.SourceChannel), null)]
    [MapValue(nameof(EndWorkerCostAllocationScheduleCommand.SourceDocumentRef), null)]
    internal static partial EndWorkerCostAllocationScheduleCommand ToCommand(this EndCostScheduleBody body, string scheduleRefId);
}
