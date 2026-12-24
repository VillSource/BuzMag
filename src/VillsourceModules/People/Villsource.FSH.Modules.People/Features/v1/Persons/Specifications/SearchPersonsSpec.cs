using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;

internal sealed record PersonSearchRow(Guid PersonId, PersonSummaryDto Dto);

internal sealed class SearchPersonsSpec : Specification<Person, PersonSearchRow>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<Person, object>>> SortMappings =
        new Dictionary<string, Expression<Func<Person, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["firstName"] = p => p.FirstName,
            ["lastName"] = p => p.LastName,
            ["internationalFirstName"] = p => p.InternationalFirstName,
            ["internationalLastName"] = p => p.InternationalLastName,
            ["email"] = p => p.PrimaryWorkEmail,
            ["isActive"] = p => p.IsActive,
            ["createdOnUtc"] = p => p.CreatedOnUtc
        };

    public SearchPersonsSpec(
        SearchPersonsQuery request,
        IReadOnlyCollection<Guid>? allowedPersonIds = null,
        bool useILike = true)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            bool isActive = request.IsActive.Value;
            Where(p => p.IsActive == isActive);
        }

        if (request.HasBoundUser.HasValue)
        {
            if (request.HasBoundUser.Value)
            {
                Where(p => p.UserId != null);
            }
            else
            {
                Where(p => p.UserId == null);
            }
        }

        if (allowedPersonIds is not null)
        {
            Where(p => allowedPersonIds.Contains(p.Id));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            if (useILike)
            {
                string pattern = $"%{kw}%";
                Where(p =>
                    EF.Functions.ILike(p.FirstName, pattern) ||
                    EF.Functions.ILike(p.LastName, pattern) ||
                    EF.Functions.ILike(p.InternationalFirstName, pattern) ||
                    EF.Functions.ILike(p.InternationalLastName, pattern) ||
                    EF.Functions.ILike(p.PrimaryWorkEmail, pattern) ||
                    (p.Nickname != null && EF.Functions.ILike(p.Nickname, pattern)));
            }
            else
            {
                Where(p =>
                    p.FirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.LastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.InternationalFirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.InternationalLastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    p.PrimaryWorkEmail.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (p.Nickname != null && p.Nickname.Contains(kw, StringComparison.OrdinalIgnoreCase)));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(p => p.InternationalLastName),
            sortMappings: SortMappings);

        Select(p => new PersonSearchRow(
            p.Id,
            new PersonSummaryDto(
                p.ReferenceId,
                p.UserId,
                p.Title,
                p.FirstName,
                p.MiddleName,
                p.LastName,
                p.MiddleName == null
                    ? p.Title + " " + p.FirstName + " " + p.LastName
                    : p.Title + " " + p.FirstName + " " + p.MiddleName + " " + p.LastName,
                p.InternationalTitle,
                p.InternationalFirstName,
                p.InternationalMiddleName,
                p.InternationalLastName,
                p.InternationalMiddleName == null
                    ? p.InternationalTitle + " " + p.InternationalFirstName + " " + p.InternationalLastName
                    : p.InternationalTitle + " " + p.InternationalFirstName + " " + p.InternationalMiddleName + " " + p.InternationalLastName,
                p.Nickname,
                p.PrimaryWorkEmail,
                p.WorkPhone,
                p.AvatarFileRefId,
                p.IsActive,
                0,
                p.CreatedOnUtc)));
    }
}
