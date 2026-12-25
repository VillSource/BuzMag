using FluentValidation;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

public sealed class UpdatePersonSensitiveProfileCommandValidator : AbstractValidator<UpdatePersonSensitiveProfileCommand>
{
    public UpdatePersonSensitiveProfileCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Gender)
            .Must(Gender.IsValidKey)
            .WithMessage($"Gender must be one of: {Gender.AllowedKeysDescription}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Gender));
        RuleFor(x => x.NationalityCode)
            .Must(PersonRules.IsValidCountryCode)
            .WithMessage("NationalityCode must be a 2-letter ISO country code.")
            .When(x => !string.IsNullOrWhiteSpace(x.NationalityCode));
        RuleFor(x => x.PersonalEmail)
            .Must(PersonRules.IsValidEmail)
            .WithMessage("PersonalEmail must be a valid email address.")
            .When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));
    }
}
