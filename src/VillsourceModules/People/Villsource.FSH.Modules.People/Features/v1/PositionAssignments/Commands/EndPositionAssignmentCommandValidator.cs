using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;

public sealed class EndPositionAssignmentCommandValidator : AbstractValidator<EndPositionAssignmentCommand>
{
    public EndPositionAssignmentCommandValidator()
    {
        RuleFor(x => x.AssignmentRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveToUtc).NotEmpty();
    }
}
