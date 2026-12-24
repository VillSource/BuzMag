using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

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
