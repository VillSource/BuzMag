using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed class GetWorkRelationshipAggregateByRefIdSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipAggregateByRefIdSpec(
        string workRelationshipRefId,
        WorkRelationshipLoadInclude includes = WorkRelationshipLoadInclude.All)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        string trimmed = workRelationshipRefId.Trim();

        Where(w => w.ReferenceId == trimmed);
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
