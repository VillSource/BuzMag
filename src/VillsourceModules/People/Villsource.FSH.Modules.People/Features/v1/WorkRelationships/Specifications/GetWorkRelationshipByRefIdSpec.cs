using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed class GetWorkRelationshipByRefIdSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipByRefIdSpec(string workRelationshipRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        string trimmed = workRelationshipRefId.Trim();

        Where(w => w.ReferenceId == trimmed);
        Include("Person.NameHistory");
        Include(w => w.Periods);
    }
}
