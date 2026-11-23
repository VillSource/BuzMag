using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class RemoveModelCommandValidator : AbstractValidator<RemoveModelCommand>
{
    public RemoveModelCommandValidator()
    {
        RuleFor(x => x.ProviderRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.ModelRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}