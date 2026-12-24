using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;

internal sealed class GetPersonByUserIdSpec : Specification<Person>
{
    public GetPersonByUserIdSpec(string userId, bool includeSensitive = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        string trimmed = userId.Trim();

        Where(p => p.UserId == trimmed);
        Include(p => p.NameHistory);

        if (includeSensitive)
        {
            Include(p => p.Identifications);
            Include(p => p.EmergencyContacts);
        }
    }
}
