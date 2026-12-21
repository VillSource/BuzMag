using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships;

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

public sealed class RehireWorkerCommandValidator : AbstractValidator<RehireWorkerCommand>
{
    public RehireWorkerCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EngagementCategory)
            .NotEmpty()
            .Must(EngagementCategory.IsValidKey)
            .WithMessage($"EngagementCategory must be one of: {EngagementCategory.AllowedKeysDescription}.");
        RuleFor(x => x.RehireDateUtc).NotEmpty();
        RuleFor(x => x.ProbationEndDateUtc)
            .GreaterThanOrEqualTo(x => x.RehireDateUtc)
            .When(x => x.ProbationEndDateUtc.HasValue);
        RuleFor(x => x.ExpectedEndDateUtc)
            .GreaterThanOrEqualTo(x => x.RehireDateUtc)
            .When(x => x.ExpectedEndDateUtc.HasValue);
    }
}

public sealed class ConfirmProbationCommandValidator : AbstractValidator<ConfirmProbationCommand>
{
    public ConfirmProbationCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
    }
}

public sealed class ExtendProbationCommandValidator : AbstractValidator<ExtendProbationCommand>
{
    public ExtendProbationCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.NewProbationEndDateUtc).NotEmpty();
    }
}

public sealed class UpdateWorkRelationshipTermsCommandValidator : AbstractValidator<UpdateWorkRelationshipTermsCommand>
{
    public UpdateWorkRelationshipTermsCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EngagementCategory)
            .NotEmpty()
            .Must(EngagementCategory.IsValidKey)
            .WithMessage($"EngagementCategory must be one of: {EngagementCategory.AllowedKeysDescription}.");
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
        RuleFor(x => x.NoticePeriodDays).GreaterThanOrEqualTo(0).When(x => x.NoticePeriodDays.HasValue);
    }
}

public sealed class StartLeaveOfAbsenceCommandValidator : AbstractValidator<StartLeaveOfAbsenceCommand>
{
    public StartLeaveOfAbsenceCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
    }
}

public sealed class ReturnFromLeaveCommandValidator : AbstractValidator<ReturnFromLeaveCommand>
{
    public ReturnFromLeaveCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
    }
}

public sealed class SuspendWorkerCommandValidator : AbstractValidator<SuspendWorkerCommand>
{
    public SuspendWorkerCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
    }
}

public sealed class ReinstateWorkerCommandValidator : AbstractValidator<ReinstateWorkerCommand>
{
    public ReinstateWorkerCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
    }
}

public sealed class TerminateWorkerCommandValidator : AbstractValidator<TerminateWorkerCommand>
{
    public TerminateWorkerCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.TerminationDateUtc).NotEmpty();
        RuleFor(x => x.TerminationCategory)
            .NotEmpty()
            .Must(TerminationCategory.IsValidKey)
            .WithMessage($"TerminationCategory must be one of: {TerminationCategory.AllowedKeysDescription}.");
    }
}

public sealed class CancelPreHireCommandValidator : AbstractValidator<CancelPreHireCommand>
{
    public CancelPreHireCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
