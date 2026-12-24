using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class StartLeaveOfAbsenceCommandValidator : AbstractValidator<StartLeaveOfAbsenceCommand>
{
    public StartLeaveOfAbsenceCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
    }
}
