using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Specifications;

internal sealed record PersonLookupRow(
    string ReferenceId,
    string InternationalLabel,
    string PrimaryWorkEmail,
    bool IsActive,
    string LocalName,
    string? UserId);

internal sealed class PersonLookupOptionsSpec : Specification<Person, PersonLookupRow>
{
    public PersonLookupOptionsSpec(GetPersonLookupOptionsQuery request, bool useILike = true)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            var isActive = request.IsActive.Value;
            Where(p => p.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            if (useILike)
            {
                var pattern = $"%{kw}%";
                Where(p =>
                    EF.Functions.ILike(p.FirstName, pattern) ||
                    EF.Functions.ILike(p.LastName, pattern) ||
                    EF.Functions.ILike(p.InternationalFirstName, pattern) ||
                    EF.Functions.ILike(p.InternationalLastName, pattern) ||
                    EF.Functions.ILike(p.PrimaryWorkEmail, pattern));
            }
            else
            {
                Where(p =>
                    p.FirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.LastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.InternationalFirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.InternationalLastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.PrimaryWorkEmail.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }
        }

        OrderBy(p => p.InternationalFirstName);

        Select(p => new PersonLookupRow(
            p.ReferenceId,
            p.InternationalTitle + " " + p.InternationalFirstName + " " + p.InternationalLastName,
            p.PrimaryWorkEmail,
            p.IsActive,
            p.Title + " " + p.FirstName + " " + p.LastName,
            p.UserId));
    }
}
