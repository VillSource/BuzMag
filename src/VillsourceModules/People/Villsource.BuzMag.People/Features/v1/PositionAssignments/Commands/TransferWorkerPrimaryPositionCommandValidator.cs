using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.PositionAssignments;
using Villsource.BuzMag.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.PositionAssignments.Commands;

public sealed class TransferWorkerPrimaryPositionCommandValidator : AbstractValidator<TransferWorkerPrimaryPositionCommand>
{
    public TransferWorkerPrimaryPositionCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.NewPositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
    }
}
