using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.CostAllocations;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Specifications;

internal sealed class GetCostAllocationScheduleByRefIdSpec : Specification<CostAllocationSchedule>
{
    public GetCostAllocationScheduleByRefIdSpec(string scheduleRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scheduleRefId);
        string trimmed = scheduleRefId.Trim();

        Where(s => s.ReferenceId == trimmed);
        Include(s => s.Lines);
    }
}
