using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed class GetWorkRelationshipAggregateByRefIdSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipAggregateByRefIdSpec(string workRelationshipRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        string trimmed = workRelationshipRefId.Trim();

        Where(w => w.ReferenceId == trimmed);
        Include(w => w.Person!);
        Include(w => w.Periods);
        Include(w => w.PositionAssignments);
        Include("CostAllocationSchedules.Lines");
    }
}
