using FluentValidation;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.PositionAssignments;
using Villsource.BuzMag.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.PositionAssignments.Commands;

public sealed class AssignWorkerPositionCommandValidator : AbstractValidator<AssignWorkerPositionCommand>
{
    public AssignWorkerPositionCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.PositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.AssignmentType)
            .NotEmpty()
            .Must(PositionAssignmentType.IsValidKey)
            .WithMessage($"AssignmentType must be one of: {PositionAssignmentType.AllowedKeysDescription}.");
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc)
            .GreaterThan(x => x.EffectiveFromUtc)
            .When(x => x.EffectiveToUtc.HasValue);
    }
}
