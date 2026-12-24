using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;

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
