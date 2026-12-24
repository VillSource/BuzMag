using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class UpdateTaxBranchCommandValidator : AbstractValidator<UpdateTaxBranchCommand>
{
    public UpdateTaxBranchCommandValidator()
    {
        RuleFor(x => x.LegalEntityRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.RegisteredAddress).NotNull();
        RuleFor(x => x.TaxSubId).MaximumLength(30);
    }
}