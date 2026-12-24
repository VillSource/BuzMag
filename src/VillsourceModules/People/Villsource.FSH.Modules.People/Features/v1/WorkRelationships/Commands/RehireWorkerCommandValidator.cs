using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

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
