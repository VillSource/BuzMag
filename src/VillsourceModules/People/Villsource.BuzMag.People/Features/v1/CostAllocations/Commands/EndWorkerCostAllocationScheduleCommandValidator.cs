using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.CostAllocations;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.CostAllocations.Commands;

public sealed class EndWorkerCostAllocationScheduleCommandValidator : AbstractValidator<EndWorkerCostAllocationScheduleCommand>
{
    public EndWorkerCostAllocationScheduleCommandValidator()
    {
        RuleFor(x => x.ScheduleRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveToUtc).NotEmpty();
    }
}
