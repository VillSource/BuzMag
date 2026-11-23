using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class SetProviderActiveCommandValidator : AbstractValidator<SetProviderActiveCommand>
{
    public SetProviderActiveCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}