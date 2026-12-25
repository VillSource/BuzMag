using FluentValidation;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Commands;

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
