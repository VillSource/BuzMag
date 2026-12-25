using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.PositionAssignments.Commands;

public sealed class EndPositionAssignmentCommandValidator : AbstractValidator<EndPositionAssignmentCommand>
{
    public EndPositionAssignmentCommandValidator()
    {
        RuleFor(x => x.AssignmentRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveToUtc).NotEmpty();
    }
}
