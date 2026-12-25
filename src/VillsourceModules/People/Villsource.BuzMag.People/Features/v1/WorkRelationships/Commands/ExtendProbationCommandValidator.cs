using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Commands;

public sealed class ExtendProbationCommandValidator : AbstractValidator<ExtendProbationCommand>
{
    public ExtendProbationCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.NewProbationEndDateUtc).NotEmpty();
    }
}
