using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Queries;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Queries;

public sealed class SearchProvidersQueryValidator : AbstractValidator<SearchProvidersQuery>
{
    public SearchProvidersQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).When(x => x.PageSize.HasValue);
    }
}