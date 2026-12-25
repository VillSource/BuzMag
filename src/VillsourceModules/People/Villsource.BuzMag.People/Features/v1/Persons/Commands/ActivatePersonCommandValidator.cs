using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

public sealed class ActivatePersonCommandValidator : AbstractValidator<ActivatePersonCommand>
{
    public ActivatePersonCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
