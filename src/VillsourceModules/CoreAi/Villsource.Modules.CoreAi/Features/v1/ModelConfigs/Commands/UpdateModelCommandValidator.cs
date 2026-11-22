using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class UpdateModelCommandValidator : AbstractValidator<UpdateModelCommand>
{
    public UpdateModelCommandValidator()
    {
        RuleFor(x => x.ProviderRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.ModelRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Level)
            .NotEmpty()
            .Must(level => IntelligentLevel.TryGet(level.Trim().ToUpperInvariant(), out _))
            .WithMessage("Level must be one of: NORMAL, ANALYSIS, SPECIALIST.");
    }
}