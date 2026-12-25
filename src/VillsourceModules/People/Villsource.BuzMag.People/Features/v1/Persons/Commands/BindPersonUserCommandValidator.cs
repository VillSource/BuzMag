using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

public sealed class BindPersonUserCommandValidator : AbstractValidator<BindPersonUserCommand>
{
    public BindPersonUserCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(PersonRules.MaxUserIdLength);
    }
}
