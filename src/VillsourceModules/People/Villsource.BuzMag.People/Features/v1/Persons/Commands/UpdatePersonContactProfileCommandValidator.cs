using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

public sealed class UpdatePersonContactProfileCommandValidator : AbstractValidator<UpdatePersonContactProfileCommand>
{
    public UpdatePersonContactProfileCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.PrimaryWorkEmail)
            .NotEmpty()
            .MaximumLength(PersonRules.MaxEmailLength)
            .Must(PersonRules.IsValidEmail)
            .WithMessage("PrimaryWorkEmail must be a valid email address.");
        RuleFor(x => x.Nickname).MaximumLength(PersonRules.MaxNicknameLength).When(x => !string.IsNullOrWhiteSpace(x.Nickname));
        RuleFor(x => x.WorkPhone).MaximumLength(PersonRules.MaxPhoneLength).When(x => !string.IsNullOrWhiteSpace(x.WorkPhone));
    }
}
