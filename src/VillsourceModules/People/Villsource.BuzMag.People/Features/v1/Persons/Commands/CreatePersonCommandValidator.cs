using FluentValidation;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

public sealed class CreatePersonCommandValidator : AbstractValidator<CreatePersonCommand>
{
    public CreatePersonCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(PersonRules.MaxTitleLength);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.MiddleName).MaximumLength(PersonRules.MaxNameLength).When(x => !string.IsNullOrWhiteSpace(x.MiddleName));
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.InternationalTitle).NotEmpty().MaximumLength(PersonRules.MaxTitleLength);
        RuleFor(x => x.InternationalFirstName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.InternationalMiddleName).MaximumLength(PersonRules.MaxNameLength).When(x => !string.IsNullOrWhiteSpace(x.InternationalMiddleName));
        RuleFor(x => x.InternationalLastName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.Nickname).MaximumLength(PersonRules.MaxNicknameLength).When(x => !string.IsNullOrWhiteSpace(x.Nickname));

        RuleFor(x => x.PrimaryWorkEmail)
            .NotEmpty()
            .MaximumLength(PersonRules.MaxEmailLength)
            .Must(PersonRules.IsValidEmail)
            .WithMessage("PrimaryWorkEmail must be a valid email address.");

        RuleFor(x => x.PersonalEmail)
            .MaximumLength(PersonRules.MaxEmailLength)
            .Must(PersonRules.IsValidEmail)
            .WithMessage("PersonalEmail must be a valid email address.")
            .When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));

        RuleFor(x => x.Gender)
            .Must(Gender.IsValidKey)
            .WithMessage($"Gender must be one of: {Gender.AllowedKeysDescription}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Gender));

        RuleFor(x => x.NationalityCode)
            .Must(PersonRules.IsValidCountryCode)
            .WithMessage("NationalityCode must be a 2-letter ISO country code.")
            .When(x => !string.IsNullOrWhiteSpace(x.NationalityCode));

        RuleFor(x => x.SourceChannel)
            .Must(TransactionSourceChannel.IsValidKey)
            .WithMessage($"SourceChannel must be one of: {TransactionSourceChannel.AllowedKeysDescription}.")
            .When(x => !string.IsNullOrWhiteSpace(x.SourceChannel));
    }
}
