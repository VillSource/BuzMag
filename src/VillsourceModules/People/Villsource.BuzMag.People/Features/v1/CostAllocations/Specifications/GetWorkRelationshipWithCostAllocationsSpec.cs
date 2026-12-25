using FSH.Framework.Persistence.Specifications;
using Villsource.BuzMag.People.Domain.WorkRelationships;

namespace Villsource.BuzMag.People.Features.v1.CostAllocations.Specifications;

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
