using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class HireWorkerCommandValidator : AbstractValidator<HireWorkerCommand>
{
    public HireWorkerCommandValidator()
    {
        RuleFor(x => x.PersonRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.LegalEntityRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.WorkerCode)
            .NotEmpty()
            .MaximumLength(WorkRelationshipRules.MaxWorkerCodeLength)
            .Must(WorkRelationshipRules.IsValidWorkerCode)
            .WithMessage($"WorkerCode must be {WorkRelationshipRules.MinWorkerCodeLength}-{WorkRelationshipRules.MaxWorkerCodeLength} uppercase alphanumeric characters, hyphens, or underscores.");

        RuleFor(x => x.WorkerType)
            .NotEmpty()
            .Must(WorkerType.IsValidKey)
            .WithMessage($"WorkerType must be one of: {WorkerType.AllowedKeysDescription}.");

        RuleFor(x => x.EngagementCategory)
            .NotEmpty()
            .Must(EngagementCategory.IsValidKey)
            .WithMessage($"EngagementCategory must be one of: {EngagementCategory.AllowedKeysDescription}.");

        RuleFor(x => x.HireDateUtc).NotEmpty();
        RuleFor(x => x.ProbationEndDateUtc)
            .GreaterThanOrEqualTo(x => x.HireDateUtc)
            .When(x => x.ProbationEndDateUtc.HasValue);
        RuleFor(x => x.ExpectedEndDateUtc)
            .GreaterThanOrEqualTo(x => x.HireDateUtc)
            .When(x => x.ExpectedEndDateUtc.HasValue);
        RuleFor(x => x.NoticePeriodDays)
            .GreaterThanOrEqualTo(0)
            .When(x => x.NoticePeriodDays.HasValue);

        When(x => x.InitialPrimaryPosition is not null, () =>
        {
            RuleFor(x => x.InitialPrimaryPosition!.PositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
            RuleFor(x => x.InitialPrimaryPosition!.FtePercentage)
                .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
        });
    }
}
