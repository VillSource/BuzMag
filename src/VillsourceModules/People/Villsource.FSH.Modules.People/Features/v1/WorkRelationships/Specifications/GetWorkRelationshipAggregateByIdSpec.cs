using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed class GetWorkRelationshipAggregateByIdSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipAggregateByIdSpec(Guid workRelationshipId)
    {
        Where(w => w.Id == workRelationshipId);
        Include(w => w.Person!);
        Include(w => w.Periods);
        Include(w => w.PositionAssignments);
        Include("CostAllocationSchedules.Lines");
    }
}
