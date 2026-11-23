using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Queries;

public sealed class GetProviderByRefIdQueryValidator : AbstractValidator<GetProviderByRefIdQuery>
{
    public GetProviderByRefIdQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}