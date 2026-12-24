using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class RotateProviderApiKeyCommandValidator : AbstractValidator<RotateProviderApiKeyCommand>
{
    public RotateProviderApiKeyCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.ApiKey).NotEmpty().MaximumLength(512);
    }
}