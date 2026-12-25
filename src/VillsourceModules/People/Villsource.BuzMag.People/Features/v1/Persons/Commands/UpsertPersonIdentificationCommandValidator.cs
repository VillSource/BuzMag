using FluentValidation;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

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
