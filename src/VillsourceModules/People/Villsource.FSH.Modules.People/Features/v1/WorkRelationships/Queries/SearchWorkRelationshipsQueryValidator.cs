using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Queries;

public sealed class SearchWorkRelationshipsQueryValidator : AbstractValidator<SearchWorkRelationshipsQuery>
{
    public SearchWorkRelationshipsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
        RuleFor(x => x.WorkerType)
            .Must(WorkerType.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkerType));
        RuleFor(x => x.EngagementCategory)
            .Must(EngagementCategory.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.EngagementCategory));
        RuleFor(x => x.Status)
            .Must(WorkRelationshipStatus.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
    }
}
