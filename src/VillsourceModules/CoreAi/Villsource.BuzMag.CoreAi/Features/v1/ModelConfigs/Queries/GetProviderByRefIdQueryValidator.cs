using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Queries;

public sealed class GetProviderByRefIdQueryValidator : AbstractValidator<GetProviderByRefIdQuery>
{
    public GetProviderByRefIdQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}