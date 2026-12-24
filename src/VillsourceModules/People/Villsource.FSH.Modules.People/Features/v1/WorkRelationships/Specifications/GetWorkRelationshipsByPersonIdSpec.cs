using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed class GetWorkRelationshipsByPersonIdSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipsByPersonIdSpec(Guid personId)
    {
        Where(w => w.PersonId == personId);
        Include(w => w.Periods);
        Include(w => w.PositionAssignments);
        OrderByDescending(w => w.IsPrimaryRelationship);
        ThenByDescending(w => w.HireDate);
    }
}
