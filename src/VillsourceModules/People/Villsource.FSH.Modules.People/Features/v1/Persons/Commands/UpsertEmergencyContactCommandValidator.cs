using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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
