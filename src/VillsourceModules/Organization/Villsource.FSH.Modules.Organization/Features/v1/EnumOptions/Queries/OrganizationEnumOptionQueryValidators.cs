using FluentValidation;
using Villsource.FSH.Modules.Organization.Contracts.v1.EnumOptions.Queries;

namespace Villsource.FSH.Modules.Organization.Features.v1.EnumOptions.Queries;

public sealed class GetCostCenterFunctionTypeEnumOptionsQueryValidator
    : AbstractValidator<GetCostCenterFunctionTypeEnumOptionsQuery>
{
    public GetCostCenterFunctionTypeEnumOptionsQueryValidator()
    {
        RuleFor(x => x.Keyword)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.Keyword));
    }
}

public sealed class GetDocumentTypeEnumOptionsQueryValidator
    : AbstractValidator<GetDocumentTypeEnumOptionsQuery>
{
    public GetDocumentTypeEnumOptionsQueryValidator()
    {
        RuleFor(x => x.Keyword)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.Keyword));
    }
}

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
