using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.PositionAssignments;
using Villsource.BuzMag.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.PositionAssignments.Commands;

public sealed class UpdatePositionAssignmentCommandValidator : AbstractValidator<UpdatePositionAssignmentCommand>
{
    public UpdatePositionAssignmentCommandValidator()
    {
        RuleFor(x => x.AssignmentRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc)
            .GreaterThan(x => x.EffectiveFromUtc)
            .When(x => x.EffectiveToUtc.HasValue);
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
    }
}
