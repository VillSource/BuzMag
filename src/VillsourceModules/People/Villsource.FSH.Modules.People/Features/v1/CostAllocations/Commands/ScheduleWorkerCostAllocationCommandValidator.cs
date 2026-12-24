using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Commands;

public sealed class ScheduleWorkerCostAllocationCommandValidator : AbstractValidator<ScheduleWorkerCostAllocationCommand>
{
    public ScheduleWorkerCostAllocationCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc)
            .GreaterThan(x => x.EffectiveFromUtc)
            .When(x => x.EffectiveToUtc.HasValue);

        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.CostCenterRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
            line.RuleFor(l => l.Percentage).InclusiveBetween(0.01m, 100.00m);
        });

        RuleFor(x => x.Lines)
            .Must(lines => lines is not null && lines.Sum(l => decimal.Round(l.Percentage, 2)) == 100.00m)
            .WithMessage("Cost Center allocation lines must sum to exactly 100.00%.");
    }
}
