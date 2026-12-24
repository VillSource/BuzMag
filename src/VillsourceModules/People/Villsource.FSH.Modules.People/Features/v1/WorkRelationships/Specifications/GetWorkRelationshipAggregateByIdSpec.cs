using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed class GetWorkRelationshipAggregateByIdSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipAggregateByIdSpec(
        Guid workRelationshipId,
        WorkRelationshipLoadInclude includes = WorkRelationshipLoadInclude.All)
    {
        Where(w => w.Id == workRelationshipId);
        Include(w => w.Person!);

        if (includes.HasFlag(WorkRelationshipLoadInclude.Periods))
        {
            Include(w => w.Periods);
        }

        if (includes.HasFlag(WorkRelationshipLoadInclude.PositionAssignments))
        {
            Include(w => w.PositionAssignments);
        }

        if (includes.HasFlag(WorkRelationshipLoadInclude.CostAllocations))
        {
            Include("CostAllocationSchedules.Lines");
        }
    }
}
