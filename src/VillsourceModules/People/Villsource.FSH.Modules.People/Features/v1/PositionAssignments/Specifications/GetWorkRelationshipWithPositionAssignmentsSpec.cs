using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Specifications;

internal sealed class GetWorkRelationshipWithPositionAssignmentsSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipWithPositionAssignmentsSpec(string workRelationshipRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        string trimmed = workRelationshipRefId.Trim();

        Where(w => w.ReferenceId == trimmed);
        Include(w => w.Person!);
        Include(w => w.PositionAssignments);
    }
}
