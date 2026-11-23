using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class CreateProviderCommandValidator : AbstractValidator<CreateProviderCommand>
{
    public CreateProviderCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ApiKey).NotEmpty().MaximumLength(512);
        RuleFor(x => x.BaseUrl)
            .MaximumLength(500)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri)
                         && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("BaseUrl must be a valid HTTP or HTTPS URI.")
            .When(x => !string.IsNullOrWhiteSpace(x.BaseUrl));
    }
}