using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;

internal sealed class GetPersonByRefIdSpec : Specification<Person>
{
    public GetPersonByRefIdSpec(string personRefId, bool includeSensitive = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(personRefId);
        string trimmed = personRefId.Trim();

        Where(p => p.ReferenceId == trimmed);
        Include(p => p.NameHistory);

        if (includeSensitive)
        {
            Include(p => p.Identifications);
            Include(p => p.EmergencyContacts);
        }
    }
}
