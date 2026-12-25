using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class RemoveTaxBranchCommandValidator : AbstractValidator<RemoveTaxBranchCommand>
{
    public RemoveTaxBranchCommandValidator()
    {
        RuleFor(x => x.LegalEntityRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}