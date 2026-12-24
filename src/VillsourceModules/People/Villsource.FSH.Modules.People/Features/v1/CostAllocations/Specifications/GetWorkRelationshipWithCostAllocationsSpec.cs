using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Specifications;

internal sealed class GetWorkRelationshipWithCostAllocationsSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipWithCostAllocationsSpec(string workRelationshipRefId, bool includePositionAssignments = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        string trimmed = workRelationshipRefId.Trim();

        Where(w => w.ReferenceId == trimmed);
        Include(w => w.Person!);
        Include("CostAllocationSchedules.Lines");

        if (includePositionAssignments)
        {
            Include(w => w.PositionAssignments);
        }
    }
}
