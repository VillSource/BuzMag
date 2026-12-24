using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

public sealed class BindPersonUserCommandValidator : AbstractValidator<BindPersonUserCommand>
{
    public BindPersonUserCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(PersonRules.MaxUserIdLength);
    }
}
