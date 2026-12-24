using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

public sealed class RemoveEmergencyContactCommandValidator : AbstractValidator<RemoveEmergencyContactCommand>
{
    public RemoveEmergencyContactCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EmergencyContactRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
