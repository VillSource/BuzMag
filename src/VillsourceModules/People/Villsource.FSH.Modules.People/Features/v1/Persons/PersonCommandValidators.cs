using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Persons;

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

public sealed class ChangePersonLegalNameCommandValidator : AbstractValidator<ChangePersonLegalNameCommand>
{
    public ChangePersonLegalNameCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(PersonRules.MaxTitleLength);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.MiddleName).MaximumLength(PersonRules.MaxNameLength).When(x => !string.IsNullOrWhiteSpace(x.MiddleName));
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.InternationalTitle).NotEmpty().MaximumLength(PersonRules.MaxTitleLength);
        RuleFor(x => x.InternationalFirstName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.InternationalMiddleName).MaximumLength(PersonRules.MaxNameLength).When(x => !string.IsNullOrWhiteSpace(x.InternationalMiddleName));
        RuleFor(x => x.InternationalLastName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
    }
}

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

public sealed class UpsertPersonIdentificationCommandValidator : AbstractValidator<UpsertPersonIdentificationCommand>
{
    public UpsertPersonIdentificationCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.IdentificationType)
            .NotEmpty()
            .Must(IdentificationType.IsValidKey)
            .WithMessage($"IdentificationType must be one of: {IdentificationType.AllowedKeysDescription}.");
        RuleFor(x => x.IssuingCountryCode)
            .NotEmpty()
            .Must(PersonRules.IsValidCountryCode)
            .WithMessage("IssuingCountryCode must be a 2-letter ISO country code.");
        RuleFor(x => x.DocumentNumber).NotEmpty().MaximumLength(PersonRules.MaxDocumentNumberLength);
        RuleFor(x => x.ExpiryDate)
            .GreaterThanOrEqualTo(x => x.IssuedDate!.Value)
            .When(x => x.IssuedDate.HasValue && x.ExpiryDate.HasValue);
    }
}

public sealed class RemovePersonIdentificationCommandValidator : AbstractValidator<RemovePersonIdentificationCommand>
{
    public RemovePersonIdentificationCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.IdentificationRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

public sealed class UpsertEmergencyContactCommandValidator : AbstractValidator<UpsertEmergencyContactCommand>
{
    public UpsertEmergencyContactCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.ContactName).NotEmpty().MaximumLength(PersonRules.MaxNameLength);
        RuleFor(x => x.Relationship).NotEmpty().MaximumLength(PersonRules.MaxRelationshipLength);
        RuleFor(x => x.PrimaryPhone).NotEmpty().MaximumLength(PersonRules.MaxPhoneLength);
        RuleFor(x => x.PriorityOrder).GreaterThanOrEqualTo(1);
    }
}

public sealed class RemoveEmergencyContactCommandValidator : AbstractValidator<RemoveEmergencyContactCommand>
{
    public RemoveEmergencyContactCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EmergencyContactRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

public sealed class BindPersonUserCommandValidator : AbstractValidator<BindPersonUserCommand>
{
    public BindPersonUserCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(PersonRules.MaxUserIdLength);
    }
}

public sealed class UnbindPersonUserCommandValidator : AbstractValidator<UnbindPersonUserCommand>
{
    public UnbindPersonUserCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

public sealed class ActivatePersonCommandValidator : AbstractValidator<ActivatePersonCommand>
{
    public ActivatePersonCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

public sealed class DeactivatePersonCommandValidator : AbstractValidator<DeactivatePersonCommand>
{
    public DeactivatePersonCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

public sealed class DeletePersonCommandValidator : AbstractValidator<DeletePersonCommand>
{
    public DeletePersonCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
