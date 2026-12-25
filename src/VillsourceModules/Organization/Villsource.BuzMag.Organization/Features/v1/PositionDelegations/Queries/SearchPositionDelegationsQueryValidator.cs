using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.PositionDelegations.Queries;

public sealed class SearchPositionDelegationsQueryValidator : AbstractValidator<SearchPositionDelegationsQuery>
{
    public SearchPositionDelegationsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).When(x => x.PageSize.HasValue);
        RuleFor(x => x.LegalEntityRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
        RuleFor(x => x.DelegatorPositionRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.DelegatorPositionRefId));
        RuleFor(x => x.DelegatePositionRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.DelegatePositionRefId));
    }
}