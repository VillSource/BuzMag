using FSH.Framework.Persistence.Specifications;
using Villsource.BuzMag.People.Domain.CostAllocations;

namespace Villsource.BuzMag.People.Features.v1.CostAllocations.Specifications;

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
