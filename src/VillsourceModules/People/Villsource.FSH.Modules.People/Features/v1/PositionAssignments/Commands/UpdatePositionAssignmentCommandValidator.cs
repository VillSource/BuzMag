using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;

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
