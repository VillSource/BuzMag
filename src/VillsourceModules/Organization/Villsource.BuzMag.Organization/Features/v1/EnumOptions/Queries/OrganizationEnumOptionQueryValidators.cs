using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.EnumOptions.Queries;

namespace Villsource.BuzMag.Organization.Features.v1.EnumOptions.Queries;

public sealed class GetJobLevelCategoryEnumOptionsQueryValidator
    : AbstractValidator<GetJobLevelCategoryEnumOptionsQuery>
{
    public GetJobLevelCategoryEnumOptionsQueryValidator()
    {
        RuleFor(x => x.Keyword)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.Keyword));
    }
}
