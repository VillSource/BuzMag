using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class UpdateProviderCommandValidator : AbstractValidator<UpdateProviderCommand>
{
    public UpdateProviderCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.BaseUrl)
            .MaximumLength(500)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri)
                         && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("BaseUrl must be a valid HTTP or HTTPS URI.")
            .When(x => !string.IsNullOrWhiteSpace(x.BaseUrl));
    }
}