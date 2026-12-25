using FSH.Framework.Persistence;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;

namespace Villsource.BuzMag.People.Features.v1.Persons.Specifications;

internal sealed class GetPersonNameHistorySpec : Specification<PersonNameHistory, PersonNameSliceDto>
{
    public GetPersonNameHistorySpec(Guid personId)
    {
        Where(n => n.PersonId == personId);
        OrderByDescending(n => n.EffectiveFrom);

        Select(n => new PersonNameSliceDto(
            n.ReferenceId,
            n.Title,
            n.FirstName,
            n.MiddleName,
            n.LastName,
            n.MiddleName == null
                ? n.Title + " " + n.FirstName + " " + n.LastName
                : n.Title + " " + n.FirstName + " " + n.MiddleName + " " + n.LastName,
            n.InternationalTitle,
            n.InternationalFirstName,
            n.InternationalMiddleName,
            n.InternationalLastName,
            n.InternationalMiddleName == null
                ? n.InternationalTitle + " " + n.InternationalFirstName + " " + n.InternationalLastName
                : n.InternationalTitle + " " + n.InternationalFirstName + " " + n.InternationalMiddleName + " " + n.InternationalLastName,
            n.EffectiveFrom,
            n.EffectiveTo,
            n.ChangeReason,
            n.SourceTransactionId));
    }
}
