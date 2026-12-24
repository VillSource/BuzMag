using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Queries;

public sealed class SearchPersonsQueryValidator : AbstractValidator<SearchPersonsQuery>
{
    public SearchPersonsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}
