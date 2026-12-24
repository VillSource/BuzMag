using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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
